using UnityEngine;

public class AnimalEnemyBrain : BaseAnimalBrain<AnimalEnemyBrainContext>
{
    [SerializeField, Tooltip("Состояние покоя")]
    private AIState<EnemyStateContext> idle;
    [SerializeField, Tooltip("Состояние прогулки")]
    private AIState<EnemyStateContext> patrol;

    protected override IAIState IdleState() => idle;

    [SerializeField, Tooltip("Состояние преследования")]
    private AIState<EnemyStateContext> chase;

    [SerializeField, Tooltip("Состояние атаки")]
    private AIState<EnemyStateContext> attack;
    private EnemyPhaseRunner phaseRunner;

    [SerializeField, Tooltip("Состояние Ожидания")]
    private AIState<AnimalEnemyBrainContext> waitForTarget;

    [SerializeField, Tooltip("Состояние Бегства")]
    private AIState<AnimalEnemyBrainContext> runaway;

    [SerializeField, Tooltip("Состояние Стрейфа")]
    private AIState<AnimalEnemyBrainContext> strafe;
    public override void Init(AnimalEnemyBrainContext context, IDamagable damageController = null)
    {
        phaseRunner?.Disable();
        if (idle != null) idle.Init(context);
        if (patrol != null) patrol.Init(context);
        if (chase != null) chase.Init(context);
        if (attack != null) attack.Init(context);
        if (waitForTarget != null) waitForTarget.Init(context);
        if (runaway != null) runaway.Init(context);
        if (strafe != null) strafe.Init(context);
        base.Init(context, damageController);
        phaseRunner = new EnemyPhaseRunner(context, stateMachine,
            () => context.fov.currentTarget != null ? chase : idle, ForceChangeState, ForceStop);
        if (isActiveAndEnabled) phaseRunner.Enable();
    }

    protected override void RunStates()
    {
        phaseRunner.BeforeTick();
        var runningState = stateMachine.CurrentState;
        if (runningState == null) return;
        var result = runningState.Run();
        if (stateMachine.CurrentState != runningState) return;

        switch (result)
        {
            case AIStateResult.Idle:
                stateMachine.ChangeState(idle);
                break;
            case AIStateResult.Patrol:
                stateMachine.ChangeState(patrol);
                break;
            case AIStateResult.Chase:
                stateMachine.ChangeState(chase);
                break;
            case AIStateResult.Attack:
                stateMachine.ChangeState(attack);
                break;
            case AIStateResult.Strafe:
                stateMachine.ChangeState(strafe);
                break;
            case AIStateResult.Wait:
                stateMachine.ChangeState(waitForTarget);
                break;
            case AIStateResult.MoveToStartPosition:
                stateMachine.ChangeState(runaway);
                break;

        }
        phaseRunner.AfterTick();
    }

    protected override void OnEnable() { base.OnEnable(); phaseRunner?.Enable(); }
    protected override void OnDisable() { phaseRunner?.Disable(); base.OnDisable(); }
    public override void ForceStop() { phaseRunner?.Cancel(); base.ForceStop(); }
    public override void SetPaused(bool paused) { if (paused) phaseRunner?.Cancel(); base.SetPaused(paused); }
    public override void ForceChangeState(IAIState state) { base.ForceChangeState(state); phaseRunner?.StateChanged(); }


}
