using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Инициализирует, сохраняет и загружает торговцев уровня. Торговцы должны быть дочерними объектами.</summary>
public class MerchantsManager : MonoBehaviour
{
    private const string ItemsResourcesPath = "Items/";

    private List<MerchantController> merchants = new();

    /// <summary>Находит дочерних торговцев и собирает их стартовый ассортимент.</summary>
    public void Init()
    {
        merchants = GetComponentsInChildren<MerchantController>().ToList();

        foreach (var merchant in merchants)
        {
            merchant.Init();
        }
    }

    /// <summary>Собирает состояние всех торговцев для сохранения уровня.</summary>
    public List<MerchantState> SaveMerchantsState()
    {
        var states = new List<MerchantState>();

        foreach (var merchant in merchants)
        {
            states.Add(merchant.SaveState());
        }

        return states;
    }

    /// <summary>Восстанавливает торговцев из сохранения. Те, кого в нём нет, остаются со стартовым ассортиментом.</summary>
    public void LoadMerchantsState(LevelState levelState)
    {
        var states = levelState.merchantStates;
        if (states == null || states.Count == 0) return;

        var itemsMap = new Dictionary<string, ItemSO>();
        foreach (var item in Resources.LoadAll<ItemSO>(ItemsResourcesPath))
        {
            itemsMap[item.id] = item;
        }

        foreach (var merchant in merchants)
        {
            var match = states.Find(x => x.id == merchant.id);
            if (match != null) merchant.LoadState(match, itemsMap);
        }
    }
}
