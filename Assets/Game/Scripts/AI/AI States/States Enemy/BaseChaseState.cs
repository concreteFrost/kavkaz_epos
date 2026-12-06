using UnityEngine;

public abstract class BaseChaseState<TContext> : BaseContextState<TContext, IChaseStateContext> where TContext : IChaseStateContext
{

    [SerializeField, Min(0.01f), Tooltip("Интервал обновления пути к движущейся цели, в секундах.")]
    private float pathUpdateInterval = 0.2f;

    private IEnemyPerception fov;
    private IAIMovement motor;
    private EnemyChaseHandler chaseHandler;
    private Transform pathTarget;
    private float nextPathUpdate;
    private float pathDistance;
    private bool hasCompletePath;

    public override void Enter()
    {
        fov = context.fov;
        motor = context.Motor;
        chaseHandler = context.ChaseHandler;

        chaseHandler.ResetChaseState();
        motor.ResetLockTarget();
        motor.IsSprinting = true;
        pathTarget = null;
        hasCompletePath = false;
        nextPathUpdate = Time.time;
    }

    public override AIStateResult Run()
    {
        if (context.damageController != null && context.damageController.IsKnockedOut)
        {
            chaseHandler.ResetChaseState();
            motor.StopMovement();
            hasCompletePath = false;
            nextPathUpdate = Time.time;
            return AIStateResult.None;
        }

        if (fov.currentTarget == null || fov.currentTarget.IsDead)
            return AIStateResult.Idle;

        bool isTargetVisible = fov.IsTargetVisible();
        chaseHandler.UpdateLostTargetTimer(isTargetVisible);
        if (chaseHandler.HasLostTargetTimerExceeded())
            return AIStateResult.Patrol;

        Transform target = fov.currentTarget.GetOrigin();
        if (target != pathTarget || Time.time >= nextPathUpdate)
        {
            pathTarget = target;
            nextPathUpdate = Time.time + pathUpdateInterval;
            hasCompletePath = motor.TryMoveTo(target.position, out pathDistance);
        }

        if (!hasCompletePath)
            return AIStateResult.Wait;

        // Между обновлениями пути цель может отойти дальше рассчитанной конечной точки.
        float distanceToTarget = Mathf.Max(pathDistance, Vector3.Distance(context.self.position, target.position));
        if (chaseHandler.IsTargetFar(distanceToTarget))
            return AIStateResult.MoveToStartPosition;
        if (chaseHandler.IsCloseToAttack(distanceToTarget) && isTargetVisible)
            return AIStateResult.Attack;

        return AIStateResult.None;
    }

    public override void Exit()
    {
        motor.StopMovement();
        motor.ResetSprint();
        pathTarget = null;
    }
}
