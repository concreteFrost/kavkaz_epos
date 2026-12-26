using UnityEngine;

/// <summary>Опыт за убийство: каждый уровень врага выше первого добавляет долю базовой награды.</summary>
public static class ExperienceRewardFormula
{
    private const float BonusPerLevel = 0.1f;

    /// <summary>Возвращает награду за врага указанного уровня, округлённую до целого.</summary>
    public static int GetReward(int baseReward, int enemyLevel)
    {
        int levelsAboveFirst = Mathf.Max(1, enemyLevel) - 1;
        return Mathf.RoundToInt(baseReward * (1f + BonusPerLevel * levelsAboveFirst));
    }
}
