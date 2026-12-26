using UnityEngine;
using System.Collections.Generic;
using System;

/// <summary>Результат покупки: успех или причина отказа для показа игроку.</summary>
public class PurchaseInfo
{
    public bool success;
    public string message; 
}

/// <summary>Товары, которые появляются у торговца после выполнения квеста.</summary>
[Serializable]
public class MerchantQuestGoods
{
    public MerchantGoodsSO goodsSO;
    public QuestSO targetQuestSO;

    /// <summary>Товары уже завезены. Хранится в сохранении, а не в Inspector.</summary>
    [NonSerialized] public bool wasGranted;
}

#region Save Data

/// <summary>Сохранённое состояние одного товара.</summary>
[Serializable]
public class MerchantItemState
{
    public string itemId;
    public int quantity;
    public float durability;
    public int weaponLevel;
}

/// <summary>Сохранённое состояние торговца: остатки и квесты, товары за которые уже завезены.</summary>
[Serializable]
public class MerchantState
{
    public string id;
    public List<MerchantItemState> items = new();
    public List<string> grantedQuestIds = new();
}

#endregion


/// <summary>Точка торговли (стол, прилавок и т. п.): хранит ассортимент, продаёт товары и пополняется за выполненные квесты.</summary>
[RequireComponent(typeof(UniqueId))]
public class MerchantController : QuestCompletionObserver, IInteractable
{
    [SerializeField] private string interactionName;
    public List<ItemData> activeItems = new();
    
    [SerializeField] private MerchantGoodsSO initialMerchantGoodsSO;
    [SerializeField] private List<MerchantQuestGoods> merchantQuestGoods = new();

    [SerializeField, Tooltip("Настройки улучшения оружия. Нужны торговцам, которые продают оружие выше первого уровня.")]
    private WeaponUpgradeSettingsSO weaponUpgradeSettings;


    [HideInInspector] public string id;

    public static Action<MerchantController, IPlayerInteractor> MerchantInteracted;

    #region IInteractable Contract
    public bool HasInteracted { get; set; }

    /// <summary>Название торговца для подсказки взаимодействия и заголовка окна.</summary>
    public string InteractionName()=> interactionName;

    /// <summary>Текст действия в подсказке взаимодействия.</summary>
    public string ActionText()=> "Торговать";

    /// <summary>Тип взаимодействия, определяет анимацию игрока.</summary>
    public ItemInteractionType InteractType()=> ItemInteractionType.Item;

    /// <summary>Торговец доступен всегда.</summary>
    public bool CanInteract()=> true;

    #endregion

    /// <summary>Собирает стартовый ассортимент. Вызывается один раз, когда квесты уже загружены.</summary>
    public void Init()
    {
        id = GetComponent<UniqueId>().uniqueId;

        if (initialMerchantGoodsSO != null) AddItems(initialMerchantGoodsSO.goods);

        GrantCompletedQuestGoods();
    }

    /// <summary>Завозит партию товаров. Из непроданного оружия одной модели оставляет только самый высокий уровень.</summary>
    public void AddItems(List<ItemData> items)
    {
        foreach(var i in items)
        {
            if (HasBetterWeapon(i)) continue;

            RemoveOutdatedWeapons(i);
            AddItem(i);
        }
    }

    /// <summary>Есть ли уже в ассортименте такое же оружие более высокого уровня. Нужно, если квесты выполнены не по порядку.</summary>
    private bool HasBetterWeapon(ItemData item) =>
        activeItems.Exists(x => IsSameWeapon(x, item) && x.WeaponLevel > item.WeaponLevel);

    /// <summary>Убирает из ассортимента такое же оружие более низкого уровня.</summary>
    private void RemoveOutdatedWeapons(ItemData item) =>
        activeItems.RemoveAll(x => IsSameWeapon(x, item) && x.WeaponLevel < item.WeaponLevel);

    /// <summary>Проверяет, что оба предмета — оружие одной модели.</summary>
    private static bool IsSameWeapon(ItemData first, ItemData second) =>
        first?.itemSO is WeaponSO && second?.itemSO is WeaponSO && first.itemSO.id == second.itemSO.id;

    /// <summary>Добавляет копию товара, не меняя исходные данные. Стакаемые предметы объединяет с имеющимися, остальные хранит отдельно: у них свои уровень и прочность.</summary>
    public void AddItem(ItemData item)
    {
        if (item == null || item.itemSO == null || item.quantity <= 0) return;

        var match = item.itemSO.IsStackable()
            ? activeItems.Find(x => x.itemSO.id == item.itemSO.id)
            : null;

        if (match != null)
        {
            match.quantity += item.quantity;
            return;
        }

        activeItems.Add(item.CreateInstance());
    }

    /// <summary>Цена покупки одной штуки с надбавкой за уровень оружия. Ноль означает, что предмет не продаётся.</summary>
    public int GetPrice(ItemData item)
    {
        int basePrice = item.itemSO.Price;
        if (basePrice <= 0 || item is not WeaponData || item.WeaponLevel <= 1) return basePrice;

        if (weaponUpgradeSettings == null)
        {
            Debug.LogError($"{name}: не назначены настройки улучшения оружия, «{item.itemSO.itemName}» нельзя оценить.", this);
            return 0;
        }

        return weaponUpgradeSettings.GetReadyWeaponPrice(basePrice, item.WeaponLevel);
    }

    /// <summary>Продаёт товар игроку: проверяет условия, списывает деньги, уменьшает остаток и передаёт копию в инвентарь. При отказе ничего не меняет.</summary>
    public PurchaseInfo TrySellItem(IPlayerInteractor interactor, ItemData stock, int quantity)
    {
        if (interactor == null || stock == null || stock.itemSO == null) return new PurchaseInfo{success = false, message = "Покупку совершить не удалось"};
        if (!activeItems.Contains(stock)) return new PurchaseInfo{success = false, message = "Товар не найден"};
        if (quantity <= 0 || quantity > stock.quantity) return new PurchaseInfo{success = false, message="Неверное количество товара"};
        if (!stock.itemSO.IsStackable() && quantity > 1) return new PurchaseInfo { success = false, message = "Этот предмет продаётся по одному" };
        int price = GetPrice(stock);
        if (price <= 0) return new PurchaseInfo { success = false, message = "Этот предмет не продаётся" };

        if (!interactor.MoneyManager.TrySpendMoney(price * quantity)) return new PurchaseInfo{success = false, message = "Недостаточно золота"};

        ItemData purchased = stock.CreateInstance();
        purchased.quantity = quantity;

        stock.quantity -= quantity;
        if (stock.quantity == 0) activeItems.Remove(stock);

        interactor.DistributeItemToInventory(purchased);
        return new PurchaseInfo{success = true, message=""};
    }

    /// <summary>Сообщает интерфейсу, что игрок начал торговлю. Остальных персонажей игнорирует.</summary>
    public void Interact(IInteractor picker)
    {
        if(picker is not IPlayerInteractor) return;

        MerchantInteracted?.Invoke(this, picker as IPlayerInteractor);

    }

    #region Quest Goods

    /// <summary>Завозит товары, привязанные к только что выполненному квесту.</summary>
    protected override void React(QuestSO questSO)
    {
        foreach (var entry in merchantQuestGoods)
        {
            if (entry.targetQuestSO != null && entry.targetQuestSO.id == questSO.id)
                Grant(entry);
        }
    }

    /// <summary>Завозит товары за квесты, выполненные, пока торговца не было в сцене.</summary>
    private void GrantCompletedQuestGoods()
    {
        if (GlobalQuestManager.Instance == null) return;

        foreach (var entry in merchantQuestGoods)
        {
            if (entry.targetQuestSO != null && GlobalQuestManager.Instance.IsQuestCompleted(entry.targetQuestSO))
                Grant(entry);
        }
    }

    /// <summary>Добавляет товары за квест, если они ещё не были завезены.</summary>
    private void Grant(MerchantQuestGoods entry)
    {
        if (entry.wasGranted || entry.goodsSO == null) return;

        entry.wasGranted = true;
        AddItems(entry.goodsSO.goods);
    }

    #endregion

    #region Save / Load

    /// <summary>Собирает остатки и выданные за квесты товары для сохранения.</summary>
    public MerchantState SaveState()
    {
        var state = new MerchantState { id = id };

        foreach (var item in activeItems)
        {
            state.items.Add(new MerchantItemState
            {
                itemId = item.itemSO.id,
                quantity = item.quantity,
                durability = item.durability,
                weaponLevel = item.WeaponLevel
            });
        }

        foreach (var entry in merchantQuestGoods)
        {
            if (entry.wasGranted) state.grantedQuestIds.Add(entry.targetQuestSO.id);
        }

        return state;
    }

    /// <summary>Заменяет стартовый ассортимент сохранёнными остатками.</summary>
    public void LoadState(MerchantState state, IReadOnlyDictionary<string, ItemSO> itemsMap)
    {
        activeItems.Clear();

        foreach (var saved in state.items)
        {
            if (!itemsMap.TryGetValue(saved.itemId, out var itemSO))
            {
                Debug.LogWarning($"Товар с ID {saved.itemId} не найден в Resources/Items.", this);
                continue;
            }

            var item = new ItemData
            {
                itemSO = itemSO,
                quantity = saved.quantity,
                durability = saved.durability,
                WeaponLevel = saved.weaponLevel
            };

            activeItems.Add(item.CreateInstance());
        }

        foreach (var entry in merchantQuestGoods)
        {
            entry.wasGranted = entry.targetQuestSO != null && state.grantedQuestIds.Contains(entry.targetQuestSO.id);
        }

        GrantCompletedQuestGoods();
    }

    #endregion
}
