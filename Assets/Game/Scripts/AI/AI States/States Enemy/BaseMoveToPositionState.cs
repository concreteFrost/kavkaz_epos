using UnityEngine;

public abstract class BaseMoveToPositionState<TContext> : BaseContextState<TContext, IReturnHomeContext> where TContext : IReturnHomeContext
{

    private bool hasDestination;
    protected virtual bool ValidatePathEachFrame => true;
    protected virtual bool StopOnExit => false;

    public override void Enter()
    {
        context.fov.StartCheckCooldown();
        context.fov.ResetLockedTarget();
        context.Motor.ResetLockTarget();
        context.Motor.ResetSprint();
        context.Motor.StopMovement();
        if (ValidatePathEachFrame)
        {
            context.Motor.MoveCharacter(context.permamentPosition);
            hasDestination = true;
        }
        else hasDestination = context.Motor.TryMoveTo(context.permamentPosition);
        context.Motor.IsSprinting = true;
    }

    public override AIStateResult Run()
    {
        if (ValidatePathEachFrame && !context.agentController.HasCompletePath(context.self.position, context.permamentPosition))
            return AIStateResult.Patrol;
        if (context.agentController.HasReachedDestination()) return AIStateResult.Idle;
        if (!ValidatePathEachFrame && (!hasDestination || !context.agentController.HasActivePath))
            return AIStateResult.Patrol;
        context.fov.CheckTargets();
        return context.fov.currentTarget != null ? AIStateResult.Chase : AIStateResult.None;
    }

    public override void Exit()
    {
        if (!StopOnExit) return;
        context.Motor.StopMovement();
        context.Motor.ResetSprint();
    }
}
