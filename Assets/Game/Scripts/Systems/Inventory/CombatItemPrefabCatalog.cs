using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Общий каталог префабов оружия и щитов на время игрового запуска.</summary>
internal static class CombatItemPrefabCatalog
{
    private const string WeaponsPath = "Weapons";
    private const string ShieldsPath = "Shields";
    private static Dictionary<string, GameObject> prefabsById;
    private static List<CombatItemSO> items;

    internal static IReadOnlyList<CombatItemSO> Items
    {
        get
        {
            EnsureLoaded();
            return items;
        }
    }

    // Сброс необходим и при отключённой перезагрузке домена в редакторе.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        prefabsById = null;
        items = null;
    }

    internal static bool TryGetPrefab(string id, out GameObject prefab)
    {
        EnsureLoaded();
        return prefabsById.TryGetValue(id, out prefab);
    }

    private static void EnsureLoaded()
    {
        if (prefabsById != null) return;

        var loadedPrefabs = new Dictionary<string, GameObject>();
        var loadedItems = new List<CombatItemSO>();
        AddPrefabs(Resources.LoadAll<GameObject>(WeaponsPath), loadedPrefabs, loadedItems);
        AddPrefabs(Resources.LoadAll<GameObject>(ShieldsPath), loadedPrefabs, loadedItems);
        items = loadedItems;
        prefabsById = loadedPrefabs;
    }

    private static void AddPrefabs(GameObject[] prefabs, Dictionary<string, GameObject> result,
        List<CombatItemSO> resultItems)
    {
        foreach (GameObject prefab in prefabs)
        {
            CombatItemSO item;
            if (prefab.TryGetComponent(out Weapon weapon))
                item = weapon.WeaponData();
            else if (prefab.TryGetComponent(out Shield shield))
                item = shield.ShieldData();
            else
                continue;

            if (item == null || string.IsNullOrEmpty(item.id))
                throw new InvalidOperationException($"У префаба «{prefab.name}» не задан предмет или его ID.");
            if (!result.TryAdd(item.id, prefab))
                throw new InvalidOperationException($"Несколько префабов боевых предметов имеют ID «{item.id}».");
            resultItems.Add(item);
        }
    }
}
