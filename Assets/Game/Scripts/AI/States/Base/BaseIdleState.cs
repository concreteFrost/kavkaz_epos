
public abstract class BaseIdleState<TContext> : BaseContextState<TContext, IIdleStateContext> where TContext : IIdleStateContext
{


    private EnemyIdleHandler idleHandler;
    private EnemyCombatHandler combatHandler;
    private IAIMovement motor;
    private IEnemyPerception fov;
    private IEnemyNotifier notifierManager;
    protected ICharacterAudio audioManager;
    protected virtual bool CanStartPatrol => context.SpecialActionAnimator == null || !context.SpecialActionAnimator.IsSpecialActionInProgress;

    public override void Enter()
    {


        motor = context.Motor;
        fov = context.fov;
        notifierManager = context.notifierManager;
        idleHandler = context.IdleHandler;

        combatHandler = context.CombatHandler;
        audioManager = context.audioManager;

        motor.StopMovement();
        motor.ResetSprint();

        fov.ResetLockedTarget();
        motor.ResetLockTarget();

        idleHandler.SetMaxIdleTime();
        idleHandler.ResetIdleState();

        combatHandler.ResetCombatState(resetStrafeDecision: true);

    }

    public override AIStateResult Run()
    {

        if (fov.currentTarget != null)
        {

            if (notifierManager != null)
                notifierManager.Notify(fov.currentTarget);
            if (audioManager != null)
                audioManager.PlayAlert();
            return AIStateResult.Chase;
        }

        fov.CheckTargets();


        idleHandler.UpdateCurrentIdleTime();

        if (idleHandler.HasIdleTimeFinished() && CanStartPatrol)
            return AIStateResult.Patrol;

        return AIStateResult.None;
    }

    public override void Exit()
    {
        idleHandler.ResetIdleState();

    }
}





