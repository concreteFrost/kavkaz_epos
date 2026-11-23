using UnityEngine;

public sealed class FriendlyAnimalIdleState : BaseFriendlyAnimalIdleState
{
    [Header("Пауза перед прогулкой")]
    [SerializeField, Min(0f), Tooltip("Минимальное время покоя перед прогулкой, в секундах.")]
    private float minPatrolDelay = 8f;

    [SerializeField, Min(0f), Tooltip("Максимальное время покоя перед прогулкой, в секундах.")]
    private float maxPatrolDelay = 15f;

    private float patrolAt;

    /// <summary>Запускает обычное поведение покоя и выбирает время начала прогулки.</summary>
    public override void Enter()
    {
        base.Enter();
        patrolAt = Time.time + Random.Range(minPatrolDelay, Mathf.Max(minPatrolDelay, maxPatrolDelay));
    }

    /// <summary>Переходит к прогулке по таймеру после завершения текущего специального действия.</summary>
    public override AIStateResult Run()
    {
        if (Time.time >= patrolAt && !context.animatorController.isSpecialActionInProgress)
            return AIStateResult.Patrol;

        return base.Run();
    }
}
