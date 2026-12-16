using UnityEngine;

public struct CombatTempo
{
    public float attackCooldown;
    public float strafeChance;
    public float strafeDuration;
}

/// <summary>Хранит агрессию конкретного персонажа и рассчитывает темп его боя.</summary>
public class AggressionHandler
{
    private const float MinAttackCooldown = 0.2f;
    private const float MaxAttackCooldown = 3f;
    private const float MinStrafeDuration = 0.5f;
    private const float MaxStrafeDuration = 5f;
    private readonly float initialAggression;
    public float Aggression { get; private set; }

    public AggressionHandler(float initialAggression)
    {
        this.initialAggression = Mathf.Clamp01(initialAggression);
        Aggression = this.initialAggression;
    }

    /// <summary>Применяет уровень агрессии активной фазы без изменения профиля.</summary>
    public void SetAggression(float value) => Aggression = Mathf.Clamp01(value);
    public void ChangeAggression(float amount) => SetAggression(Aggression + amount);
    /// <summary>Возвращает агрессию первой фазы новой попытки.</summary>
    public void ResetAggression() => Aggression = initialAggression;

    /// <summary>Определяет паузы и стрейф. Количество ударов в серии не меняется.</summary>
    public CombatTempo GetCombatTempo() => new CombatTempo
    {
        attackCooldown = Mathf.Lerp(MaxAttackCooldown, MinAttackCooldown, Aggression),
        strafeChance = 1f - Aggression,
        strafeDuration = Mathf.Lerp(MaxStrafeDuration, MinStrafeDuration, Aggression)
    };
}