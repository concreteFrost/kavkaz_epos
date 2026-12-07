using UnityEngine;

public struct CombatTempo
{
    public float attackCooldown;
    public float strafeChance;
    public float strafeDuration;
}

public class AggressionHandler
{
    private const float MinAttackCooldown = 0.2f;
    private const float MaxAttackCooldown = 3f;
    private const float MinStrafeDuration = 0.5f;
    private const float MaxStrafeDuration = 5f;

    private readonly CharacterBehaviourStatsSO stats;
    private bool hasOverride;
    private float currentAggression;

    public float Aggression => hasOverride ? currentAggression : Mathf.Clamp01(stats.aggression);

    public AggressionHandler(CharacterBehaviourStatsSO stats)
    {
        this.stats = stats;
    }

    /// <summary>Задаёт агрессию конкретного персонажа, не изменяя общий ассет статов.</summary>
    public void SetAggression(float value)
    {
        currentAggression = Mathf.Clamp01(value);
        hasOverride = true;
    }

    /// <summary>Увеличивает или уменьшает текущую агрессию на указанную величину.</summary>
    public void ChangeAggression(float amount) => SetAggression(Aggression + amount);

    /// <summary>Возвращает персонажа к агрессии из Behaviour Stats.</summary>
    public void ResetAggression() => hasOverride = false;

    /// <summary>Рассчитывает общий темп боя. Агрессия не меняет количество ударов в серии.</summary>
    public CombatTempo GetCombatTempo()
    {
        float value = Aggression;
        return new CombatTempo
        {
            attackCooldown = Mathf.Lerp(MaxAttackCooldown, MinAttackCooldown, value),
            strafeChance = 1f - value,
            strafeDuration = Mathf.Lerp(MaxStrafeDuration, MinStrafeDuration, value)
        };
    }
}
