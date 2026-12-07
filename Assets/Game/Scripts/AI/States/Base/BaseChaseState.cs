using UnityEngine;

public abstract class BaseChaseState<TContext> : BaseContextState<TContext, IChaseStateContext> where TContext : IChaseStateContext
{

    [SerializeField, Min(0f)]
    private float pathUpdateInterval = 0.2f;

    private Transform pathTarget;
    private float nextPathUpdate;
    private float pathDistance;
    private bool hasCompletePath;

    private IEnemyPerception fov;
    private IAIMovement motor;
    private EnemyChaseHandler chaseHandler;

    public override void Enter()
    {
        fov = context.fov;
        motor = context.Motor;
        chaseHandler = context.ChaseHandler;

        chaseHandler.ResetChaseState();
        pathTarget = null;
        hasCompletePath = false;
        nextPathUpdate = Time.time;
        motor.ResetLockTarget();
        motor.IsSprinting = true;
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
        if (chaseHandler.IsCloseToAttack(distanceToTarget))
        {
            if (isTargetVisible) return AIStateResult.Attack;

            // У близкой цели за спиной путь уже может закончиться, поэтому разворачиваемся без бега.
            motor.StopMovement();
            motor.RotateToTarget(target.position);
        }

        return AIStateResult.None;
    }

    public override void Exit()
    {
        motor.StopMovement();
        motor.ResetSprint();
    }
}
