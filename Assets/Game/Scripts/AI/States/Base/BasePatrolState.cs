using UnityEngine;

public abstract class BasePatrolState<TContext> : BaseContextState<TContext, IPatrolStateContext> where TContext : IPatrolStateContext
{

    [SerializeField, Min(1), Tooltip("Количество попыток найти достижимую точку прогулки.")]
    private int maxDestinationAttempts = 10;
    [SerializeField, Min(0f), Tooltip("Максимальное расстояние поиска точки на NavMesh, в метрах.")]
    private float sampleDistance = 2f;
    [SerializeField, Min(0f), Tooltip("Ограничение времени прогулки. Ноль отключает ограничение.")]
    private float maxWalkTime;
    [SerializeField, Tooltip("Выбирать точки относительно исходной позиции, а не текущей.")]
    private bool patrolFromHome;

    private IAIMovement motor;
    private IAINavigation agentController;
    private IEnemyPerception fov;
    private EnemyPatrolHandler patrolStateTracker;
    private IEnemyNotifier notifierManager;
    private bool hasDestination;
    private float walkUntil;

    public override void Enter()
    {
        motor = context.Motor;
        fov = context.fov;
        agentController = context.agentController;
        patrolStateTracker = context.PatrolHandler;
        notifierManager = context.notifierManager;

        fov.ResetLockedTarget();
        motor.ResetLockTarget();
        motor.ResetSprint();

        hasDestination = TryStartWalk();
        walkUntil = Time.time + maxWalkTime;
    }

    private bool TryStartWalk()
    {
        if (!agentController.IsOnNavMesh) return false;

        if (patrolStateTracker.HasReachedMaxWalks())
        {
            patrolStateTracker.ResetPatrol();
            return motor.TryMoveTo(context.permamentPosition);
        }

        Vector3 origin = patrolFromHome ? context.permamentPosition : context.self.position;
        float radius = patrolStateTracker.GetMaxPatrolRadius();
        for (int i = 0; i < maxDestinationAttempts; i++)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 candidate = origin + new Vector3(offset.x, 0f, offset.y);
            if (!agentController.TryProjectToNavMesh(candidate, sampleDistance, out Vector3 destination)) continue;

            Vector3 fromOrigin = destination - origin;
            fromOrigin.y = 0f;
            if (patrolFromHome && fromOrigin.sqrMagnitude > radius * radius) continue;
            if (!motor.TryMoveTo(destination)) continue;

            patrolStateTracker.IncrementWalks();
            return true;
        }

        return false;
    }

    public override AIStateResult Run()
    {
        if (fov.currentTarget != null)
        {
            if (notifierManager != null)
                notifierManager.Notify(fov.currentTarget);
            return AIStateResult.Chase;
        }

        fov.CheckTargets();

        if (!hasDestination || !agentController.HasActivePath || agentController.HasReachedDestination())
            return AIStateResult.Idle;
        if (maxWalkTime > 0f && Time.time >= walkUntil)
            return AIStateResult.Idle;

        return AIStateResult.None;
    }

    public override void Exit() => motor.StopMovement();
}
