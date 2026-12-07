using UnityEngine;

public sealed class FriendlyAnimalPatrolState : BaseContextState<AnimalFriendlyBrainContext, IFriendlyPatrolContext>
{
    [SerializeField, Min(0f), Tooltip("Радиус выбора цели прогулки от исходной позиции, в метрах.")]
    private float patrolRadius = 6f;

    [SerializeField, Min(1), Tooltip("Максимальное количество попыток выбрать достижимую точку за одну прогулку.")]
    private int maxDestinationAttempts = 4;

    [SerializeField, Min(0.1f), Tooltip("Ограничение времени прогулки на случай, если путь оказался заблокирован, в секундах.")]
    private float maxWalkTime = 15f;

    [SerializeField, Min(0f), Tooltip("Максимальное расстояние поиска точки на NavMesh, в метрах.")]
    private float sampleDistance = 1f;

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
        if (!hasDestination || Time.time >= walkUntil || !context.agentController.HasActivePath)
            return AIStateResult.Idle;

        return AIStateResult.None;
    }

    /// <summary>Останавливает движение при выходе из состояния прогулки.</summary>
    public override void Exit() => context.motor.StopMovement();

    /// <summary>Подбирает достижимую точку в пределах радиуса от исходной позиции и запускает движение к ней.</summary>
    private bool TryStartWalk()
    {
        var agent = context.agentController;
        if (!agent.IsOnNavMesh || patrolRadius <= 0f) return false;

        Vector3 origin = context.homePosition;
        float radiusSquared = patrolRadius * patrolRadius;

        for (int i = 0; i < maxDestinationAttempts; i++)
        {
            Vector2 offset = Random.insideUnitCircle * patrolRadius;
            Vector3 candidate = origin + new Vector3(offset.x, 0f, offset.y);
            if (!agent.TryProjectToNavMesh(candidate, sampleDistance, out Vector3 destination)) continue;

            Vector3 fromHome = destination - origin;
            fromHome.y = 0f;
            if (fromHome.sqrMagnitude <= radiusSquared && agent.TryMoveTo(destination))
                return true;
        }

        return false;
    }
}
