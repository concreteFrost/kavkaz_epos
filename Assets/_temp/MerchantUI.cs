using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Окно торговли: сетка товаров, описание выбранного предмета и полоса сделки.</summary>
public class MerchantUI : MonoBehaviour
{
    private const string BuyActionText = "Купить";

    [Tooltip("Содержимое окна. Сам компонент должен висеть на объекте, который всегда активен.")]
    [SerializeField] private GameObject wrapper;
    [SerializeField] private TextMeshProUGUI merchantNameText;
    [SerializeField] private TextMeshProUGUI balanceText;

    [Header("Сетка")]
    [SerializeField] private InventoryItemUI cellPrefab;
    [SerializeField] private GridLayoutGroup grid;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField, Min(1), Tooltip("Количество ячеек в строке. Должно совпадать с тем, сколько их помещается в сетке.")]
    private int columns = 5;
    [SerializeField, Min(0), Tooltip("Минимальное количество ячеек. Свободные показываются пустыми.")]
    private int minCells = 35;

    [Header("Панели")]
    [SerializeField] private ItemDescriptionPanelUI descriptionPanel;
    [SerializeField] private MerchantDealPanelUI dealPanel;

    private readonly List<InventoryItemUI> cells = new();

    private MerchantController merchant;
    private IPlayerInteractor interactor;
    private ItemData selectedItem;

    /// <summary>Подготавливает полосу сделки. Вызывается один раз до первого открытия.</summary>
    public void Init()
    {
        dealPanel.Init();
        dealPanel.DealRequested += OnDealRequested;
    }

    /// <summary>Отписывается от баланса при уничтожении окна.</summary>
    private void OnDestroy() => UnsubscribeBalance();

    /// <summary>Открывает окно с ассортиментом указанного торговца.</summary>
    public void Show(MerchantController merchant, IPlayerInteractor interactor)
    {
        UnsubscribeBalance();

        this.merchant = merchant;
        this.interactor = interactor;

        merchantNameText.text = merchant.InteractionName();
        interactor.MoneyManager.NotifyBalance += UpdateBalance;
        UpdateBalance(interactor.MoneyManager.CurrentBalance);

        wrapper.SetActive(true);
        Redraw(0);
        scrollRect.verticalNormalizedPosition = 1f;
    }

    /// <summary>Закрывает окно и забывает торговца и покупателя.</summary>
    public void Close()
    {
        UnsubscribeBalance();

        merchant = null;
        interactor = null;
        selectedItem = null;
        wrapper.SetActive(false);
    }

    /// <summary>Возвращает фокус с полосы сделки на предмет.</summary>
    /// <returns>False, если возвращаться некуда и окно можно закрывать.</returns>
    public bool TryStepBack()
    {
        if (merchant == null || !dealPanel.IsFocused) return false;

        FocusCell(merchant.activeItems.IndexOf(selectedItem));
        return true;
    }

    /// <summary>Меняет количество с крестовины геймпада, пока полоса сделки в фокусе.</summary>
    public void ChangeQuantity(int direction)
    {
        if (merchant != null && dealPanel.IsFocused) dealPanel.ChangeQuantity(direction);
    }

    #region Grid

    /// <summary>Перерисовывает ассортимент и ставит фокус на предмет с указанным индексом или ближайший к нему.</summary>
    private void Redraw(int focusIndex)
    {
        var items = merchant.activeItems;
        EnsureCells(Mathf.Max(minCells, items.Count));

        var filledCells = new List<Selectable>();

        for (int i = 0; i < cells.Count; i++)
        {
            if (i >= items.Count)
            {
                cells[i].RemoveData();
                continue;
            }

            cells[i].UpdateImageDate(items[i], interactor.StatsController);
            filledCells.Add(cells[i].GetComponent<Selectable>());
        }

        UINavigationUtils.SetupGridNavigation(filledCells, columns);

        if (items.Count == 0)
        {
            selectedItem = null;
            descriptionPanel.HidePanel();
            dealPanel.Hide();
            return;
        }

        int index = Mathf.Clamp(focusIndex, 0, items.Count - 1);
        SelectItem(items[index]);
        FocusCell(index);
    }

    /// <summary>Досоздаёт недостающие ячейки. Созданные раньше используются повторно.</summary>
    private void EnsureCells(int count)
    {
        while (cells.Count < count)
        {
            InventoryItemUI cell = Instantiate(cellPrefab, grid.transform);
            cell.InitInInventory((item, _) => OnItemSubmitted(item));
            cell.RemoveData();
            cell.FitToCell(grid.cellSize);
            cell.ItemOutlined += SelectItem;
            cells.Add(cell);
        }
    }

    /// <summary>Переводит фокус на ячейку. Неверный индекс игнорирует.</summary>
    private void FocusCell(int index)
    {
        if (index < 0 || index >= cells.Count) return;

        StartCoroutine(UINavigationUtils.SelectWithDelay(cells[index].gameObject));
    }

    #endregion

    #region Deal

    /// <summary>Показывает описание предмета и условия его покупки.</summary>
    private void SelectItem(ItemData item)
    {
        if (interactor == null) return;

        selectedItem = item;
        descriptionPanel.ShowPanel(item);

        int price = merchant.GetPrice(item);
        float balance = interactor.MoneyManager.CurrentBalance;
        dealPanel.Show(price, GetMaxQuantity(item, price, balance), balance, BuyActionText);
    }

    /// <summary>Считает, сколько можно купить за раз. Не меньше одного, чтобы полоса сделки показала цену, даже если денег не хватает.</summary>
    private static int GetMaxQuantity(ItemData item, int price, float balance)
    {
        if (!item.itemSO.IsStackable() || price <= 0) return 1;

        return Mathf.Max(1, Mathf.Min(item.quantity, Mathf.FloorToInt(balance / price)));
    }

    /// <summary>Переводит фокус с выбранного предмета на полосу сделки.</summary>
    private void OnItemSubmitted(ItemData item)
    {
        if (item == null) return;

        SelectItem(item);
        StartCoroutine(UINavigationUtils.SelectWithDelay(dealPanel.gameObject));
    }

    /// <summary>Проводит покупку: при успехе обновляет окно, при отказе показывает причину.</summary>
    private void OnDealRequested(int quantity)
    {
        if (merchant == null || selectedItem == null) return;

        int index = merchant.activeItems.IndexOf(selectedItem);
        PurchaseInfo result = merchant.TrySellItem(interactor, selectedItem, quantity);

        if (!result.success)
        {
            dealPanel.ShowMessage(result.message);
            return;
        }

        Redraw(index);
    }

    #endregion

    #region Balance

    /// <summary>Обновляет показанный баланс игрока.</summary>
    private void UpdateBalance(float amount) => balanceText.text = Mathf.RoundToInt(amount).ToString();

    /// <summary>Прекращает следить за балансом текущего покупателя.</summary>
    private void UnsubscribeBalance()
    {
        if (interactor != null) interactor.MoneyManager.NotifyBalance -= UpdateBalance;
    }

    #endregion
}
