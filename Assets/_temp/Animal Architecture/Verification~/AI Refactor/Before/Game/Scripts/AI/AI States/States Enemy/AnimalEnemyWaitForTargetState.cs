using UnityEngine;

public class AnimalEnemyWaitForTargetState : AIState<AnimalEnemyBrainContext>
{
    [SerializeField, Min(0.01f), Tooltip("Интервал проверки пути к недоступной цели, в секундах.")]
    private float pathCheckInterval = 0.2f;

    private EnemyWaitForTargetHandler handler;
    private float nextPathCheck;

    public override void Enter()
    {
        handler = context.stateTracker.waitForTargetHandler;
        handler.ResetWaitState();
        context.motor.StopMovement();
        context.motor.ResetSprint();
        if (context.fov.currentTarget != null)
            context.motor.SetLockTarget(context.fov.currentTarget.GetAimTransform());
        nextPathCheck = Time.time;
    }

    public override void Exit() => context.motor.ResetLockTarget();

    public override AIStateResult Run()
    {
        var target = context.fov.currentTarget;
        if (target == null || target.IsDead) return AIStateResult.Idle;

        if (Time.time >= nextPathCheck)
        {
            nextPathCheck = Time.time + pathCheckInterval;
            if (context.agentController.TryGetPathDistance(target.GetOrigin().position, out _))
                return AIStateResult.Chase;
        }

        handler.UpdateWaitTimer();
        if (handler.HasWaitTimerExceeded())
            return AIStateResult.MoveToStartPosition;

        return AIStateResult.None;
    }
}
