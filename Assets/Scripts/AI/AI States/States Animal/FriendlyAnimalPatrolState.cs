using UnityEngine;

public sealed class FriendlyAnimalPatrolState : AIState<AnimalBrainContext>
{
    [SerializeField, Min(0f), Tooltip("Радиус выбора цели прогулки от исходной позиции, в метрах.")]
    private float patrolRadius = 6f;

    [SerializeField, Min(1), Tooltip("Максимальное количество попыток выбрать достижимую точку за одну прогулку.")]
    private int maxDestinationAttempts = 4;

    [SerializeField, Min(0.1f), Tooltip("Ограничение времени прогулки на случай, если путь оказался заблокирован, в секундах.")]
    private float maxWalkTime = 15f;

    private float walkUntil;
    private bool hasDestination;

    /// <summary>Запускает прогулку и устанавливает предельное время движения.</summary>
    public override void Enter()
    {
        hasDestination = TryStartWalk();
        walkUntil = Time.time + maxWalkTime;
    }

    /// <summary>Запрашивает переход к покою, если маршрут завершился, прервался или истекло время прогулки.</summary>
    public override AIStateResult Run()
    {
        if (!hasDestination || Time.time >= walkUntil || !context.motor.HasActivePath)
            return AIStateResult.Idle;

        return AIStateResult.None;
    }

    /// <summary>Останавливает движение при выходе из состояния прогулки.</summary>
    public override void Exit() => context.motor.StopMovement();

    /// <summary>Подбирает достижимую точку в пределах радиуса от исходной позиции и запускает движение к ней.</summary>
    private bool TryStartWalk()
    {
        var motor = context.motor;
        if (!motor.IsOnNavMesh || patrolRadius <= 0f) return false;

        Vector3 origin = context.homePosition;
        float radiusSquared = patrolRadius * patrolRadius;

        for (int i = 0; i < maxDestinationAttempts; i++)
        {
            Vector2 offset = Random.insideUnitCircle * patrolRadius;
            Vector3 candidate = origin + new Vector3(offset.x, 0f, offset.y);
            if (!motor.TryProjectToNavMesh(candidate, out Vector3 destination)) continue;

            Vector3 fromHome = destination - origin;
            fromHome.y = 0f;
            if (fromHome.sqrMagnitude <= radiusSquared && motor.TryMoveTo(destination))
                return true;
        }

        return false;
    }
}
