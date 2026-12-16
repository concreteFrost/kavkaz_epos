using UnityEngine;

public abstract class BaseStrafeState<TContext> : BaseContextState<TContext, IStrafeStateContext>
    where TContext : IStrafeStateContext
{
    private EnemyStrafeHandler handler;
    private IEnemyPerception fov;
    private IAIMovement motor;
    private IStrafeMovement movement;
    private bool stayStationary;

    public override void Enter()
    {
        handler = context.StrafeHandler;
        fov = context.fov;
        motor = context.Motor;
        movement = context.CombatMovement;
        if (fov.currentTarget == null || movement == null) return;
        motor.ResetSprint();
        handler.ResetStrafeState();
        handler.SetNewMaxInStrafeTime();
        stayStationary = Random.value < context.StationaryChance;
        movement.StopStrafe();
        motor.StopMovement();
        movement.SetStrafe(true);
        motor.SetLockTarget(fov.currentTarget.GetAimTransform());
    }

    public override AIStateResult Run()
    {
        var currentTarget = fov.currentTarget;
        if (currentTarget == null || currentTarget.IsDead) return AIStateResult.Idle;
        if (movement == null) return AIStateResult.Chase;
        context.Defense?.SetDefense(true);
        handler.UpdateTimeInStrafeState();
        if (handler.IsStrafeTimeFinished()) return AIStateResult.Chase;
        Transform target = currentTarget.GetOrigin();
        if (handler.IsStrafeTargetFar(Vector3.Distance(context.self.position, target.position)))
            return AIStateResult.Chase;
        if (!stayStationary && movement.strafeCoroutine == null) movement.StartStrafe(context.self, target);
        return AIStateResult.None;
    }

    public override void Exit()
    {
        movement?.StopStrafe();
        motor.ResetLockTarget();
        movement?.SetStrafe(false);
        context.Defense?.SetDefense(false);
    }
}
