using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "Shield", menuName = ScriptablePaths.ITEMS_PATH + "/Shields/Shield")]
public class ShieldSO : CombatItemSO, IItemStats
{
    public override bool IsStackable() => false;

    [Space(10)]

    [Tooltip("Степень защиты в процентах")]
    [SerializeField] float defenceAmount;

    [Tooltip("Доля базового поглощения урона щитом после поломки.")]
    [SerializeField, Range(0f, 1f)] private float brokenDefenceFraction = 0.1f;

    public float GetDefenceBonus(bool isBroken = false) =>
        defenceAmount * (isBroken ? brokenDefenceFraction : 1f);

    public List<ItemStat> ItemStats() => new List<ItemStat>()
    {
        new ItemStat("damage reduction", GetDefenceBonus(), ItemStatFormatType.percent),
        new ItemStat("cost per hit", GetBreakdownPenalty(), ItemStatFormatType.flat)
    };

    //[Tooltip("Поглощение утраты баланса")]
    //public float balanceBlockFactor;


}
