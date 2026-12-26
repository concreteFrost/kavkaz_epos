using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class WeaponUpgradeTier
{
    public WeaponUpgradeItemSO targetItem;
    public int requiredQuantity;
    public float price;
    public int targetLevel;
}

[CreateAssetMenu(menuName = ScriptablePaths.BASE_PATH + "/Weapon Ugrade Settings", fileName = "weapon_upgrade_settings")]
public class WeaponUpgradeSettingsSO : ScriptableObject
{
    private const int PercentDivisor = 100;

    public List<WeaponUpgradeTier> tiers = new List<WeaponUpgradeTier>();

    [Header("Цена готового оружия у торговца")]
    [SerializeField, Min(0), Tooltip("Сколько процентов базовой цены добавляет каждый уровень выше первого.")]
    private int pricePercentPerLevel = 18;

    [SerializeField, Min(1), Tooltip("До какого шага цена округляется вверх, в монетах.")]
    private int priceRoundingStep = 5;

    /// <summary>Считает цену готового оружия указанного уровня. На первом уровне она равна базовой.</summary>
    public int GetReadyWeaponPrice(int basePrice, int weaponLevel)
    {
        if (weaponLevel <= 1) return basePrice;

        // Считаем в сотых долях монеты целыми числами: дробная погрешность могла бы сдвинуть цену на шаг округления.
        int price = basePrice * (PercentDivisor + pricePercentPerLevel * (weaponLevel - 1));
        int step = priceRoundingStep * PercentDivisor;

        return (price + step - 1) / step * priceRoundingStep;
    }
}
