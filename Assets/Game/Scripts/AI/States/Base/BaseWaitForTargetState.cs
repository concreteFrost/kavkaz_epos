using UnityEngine;

public abstract class BaseWaitForTargetState<TContext> : BaseContextState<TContext, IWaitForTargetContext> where TContext : IWaitForTargetContext
{

    private EnemyWaitForTargetHandler handler;
    protected virtual bool ResetSprintOnEnter => false;

    public override void Enter()
    {
        handler = context.WaitHandler;
        handler.ResetWaitState();
        context.Motor.StopMovement();
        if (ResetSprintOnEnter) context.Motor.ResetSprint();
        if (context.fov.currentTarget != null)
            context.Motor.SetLockTarget(context.fov.currentTarget.GetAimTransform());
    }

    public override AIStateResult Run()
    {
        var target = context.fov.currentTarget;
        if (target == null || target.IsDead) return AIStateResult.Idle;
        if (context.agentController.TryGetPathDistance(target.GetOrigin().position, out _))
            return AIStateResult.Chase;
        handler.UpdateWaitTimer();
        return handler.HasWaitTimerExceeded() ? AIStateResult.MoveToStartPosition : AIStateResult.None;
    }

    public override void Exit() => context.Motor.ResetLockTarget();
}
