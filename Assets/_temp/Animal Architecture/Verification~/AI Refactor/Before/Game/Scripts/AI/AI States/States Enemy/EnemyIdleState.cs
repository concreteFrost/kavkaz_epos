
public class EnemyIdleState : AIState<EnemyStateContext>
{

    private EnemyIdleHandler idleHandler;
    private EnemyCombatHandler combatHandler;
    private IAIMovement motor;
    private EnemyFOVController fov;
    private EnemyNotifierManager notifierManager;
    protected CharacterAudioManager audioManager;
    protected virtual bool CanStartPatrol => true;

    public override void Enter()
    {


        motor = context.Motor;
        fov = context.fov;
        notifierManager = context.notifierManager;
        idleHandler = context.stateTracker.idleHandler;

        combatHandler = context.stateTracker.combatHandler;
        audioManager = context.audioManager;

        // � idle ������ �������������� ����� ����� ���������� ��������
        motor.StopMovement();
        motor.ResetSprint();

        // ���������� ���� � idle �� ���������� ��������
        fov.ResetLockedTarget();
        motor.ResetLockTarget();

        // ������������� �������� � ������ ��������� �����
        idleHandler.SetMaxIdleTime();
        idleHandler.ResetIdleState();

        //���������� ������ �������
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

        // ���� ������������� ����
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





