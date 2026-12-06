public class AnimalEnemyRunawayState : AIState<AnimalEnemyBrainContext>
{
    private bool hasDestination;

    public override void Enter()
    {
        context.fov.StartCheckCooldown();
        context.fov.ResetLockedTarget();
        context.motor.StopMovement();
        context.motor.ResetLockTarget();
        context.motor.IsSprinting = true;
        hasDestination = context.motor.TryMoveTo(context.permamentPosition);
    }

    public override void Exit()
    {
        context.motor.StopMovement();
        context.motor.ResetSprint();
    }

    public override AIStateResult Run()
    {
        if (context.agentController.HasReachedDestination())
            return AIStateResult.Idle;
        if (!hasDestination || !context.agentController.HasActivePath)
            return AIStateResult.Patrol;

        context.fov.CheckTargets();
        if (context.fov.currentTarget != null)
            return AIStateResult.Chase;

        return AIStateResult.None;
    }
}
