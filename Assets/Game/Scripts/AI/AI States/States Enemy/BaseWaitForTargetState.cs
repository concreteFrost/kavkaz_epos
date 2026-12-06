using UnityEngine;

public abstract class BaseWaitForTargetState<TContext> : BaseContextState<TContext, IWaitForTargetContext> where TContext : IWaitForTargetContext
{

    private EnemyWaitForTargetHandler handler;
    private float nextPathCheck;
    protected virtual float PathCheckInterval => 0f;
    protected virtual bool AdvanceTimerBetweenChecks => false;

    public override void Enter()
    {
        handler = context.WaitHandler;
        handler.ResetWaitState();
        context.Motor.StopMovement();
        if (AdvanceTimerBetweenChecks) context.Motor.ResetSprint();
        if (context.fov.currentTarget != null)
            context.Motor.SetLockTarget(context.fov.currentTarget.GetAimTransform());
        nextPathCheck = Time.time;
    }

    public override AIStateResult Run()
    {
        var target = context.fov.currentTarget;
        if (target == null || target.IsDead) return AIStateResult.Idle;
        bool checkedPath = Time.time >= nextPathCheck;
        if (checkedPath)
        {
            nextPathCheck = Time.time + PathCheckInterval;
            bool reachable = AdvanceTimerBetweenChecks
                ? context.agentController.TryGetPathDistance(target.GetOrigin().position, out _)
                : context.agentController.HasCompletePath(context.self.position, target.GetOrigin().position);
            if (reachable) return AIStateResult.Chase;
        }
        if (checkedPath || AdvanceTimerBetweenChecks) handler.UpdateWaitTimer();
        return handler.HasWaitTimerExceeded() ? AIStateResult.MoveToStartPosition : AIStateResult.None;
    }

    public override void Exit() => context.Motor.ResetLockTarget();
}
