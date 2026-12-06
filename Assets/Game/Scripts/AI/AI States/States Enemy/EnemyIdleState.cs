
public class EnemyIdleState : AIState<EnemyStateContext>
{

    private EnemyIdleHandler idleHandler;
    private EnemyCombatHandler combatHandler;
    private IAIMovement motor;
    private EnemyFOVController fov;
    private EnemyNotifierManager notifierManager;
    private CharacterAudioManager audioManager;
    public override void Enter()
    {


        motor = context.Motor;
        fov = context.fov;
        notifierManager = context.notifierManager;
        idleHandler = context.stateTracker.idleHandler;

        combatHandler = context.stateTracker.combatHandler;
        audioManager = context.audioManager;

        // При входе в покой останавливаем предыдущее движение.
        motor.StopMovement();
        motor.ResetSprint();

        // Покой сбрасывает удержание цели.
        fov.ResetLockedTarget();
        motor.ResetLockTarget();

        // Выбираем новую длительность покоя.
        idleHandler.SetMaxIdleTime();
        idleHandler.ResetIdleState();

        // Сбрасываем данные предыдущего боя.
        combatHandler.ResetCombatState();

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

        // Продолжаем поиск цели во время ожидания.
        fov.CheckTargets();


        idleHandler.UpdateCurrentIdleTime();

        if (idleHandler.HasIdleTimeFinished())
            return AIStateResult.Patrol;

        return AIStateResult.None;
    }

    public override void Exit()
    {
        idleHandler.ResetIdleState();

    }
}
