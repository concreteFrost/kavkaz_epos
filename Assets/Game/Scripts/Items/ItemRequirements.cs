
using UnityEngine;

[System.Serializable]   
public class ItemRequirements : IItemRequirements
{
    [Tooltip("Тип характеристики, которая проверяется (например Strength, Intelligence и т.п.).")]
    public StatType statType;

    [Tooltip("Минимальное значение характеристики, необходимое для использования.")]
    public int minRequired=1;
    public bool CanUse(int level)=> level >= minRequired;    
}
