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
    private AIState<AnimalEnemyBrainContext> attack;

    [SerializeField, Tooltip("Состояние Ожидания")]
    private AIState<AnimalEnemyBrainContext> waitForTarget;

    [SerializeField, Tooltip("Состояние Бегства")]
    private AIState<AnimalEnemyBrainContext> runaway;

    [SerializeField, Tooltip("Состояние Стрейфа")]
    private AIState<AnimalEnemyBrainContext> strafe;
    public override void Init(AnimalEnemyBrainContext context, IDamagable damageController = null)
    {
        if (idle != null) idle.Init(context);
        if (patrol != null) patrol.Init(context);
        if (chase != null) chase.Init(context);
        if (attack != null) attack.Init(context);
        if (waitForTarget != null) waitForTarget.Init(context);
        if (runaway != null) runaway.Init(context);
        if (strafe != null) strafe.Init(context);
        base.Init(context, damageController);
    }

    protected override void RunStates()
    {
        switch (stateMachine.CurrentState?.Run())
        {
            case AIStateResult.Idle:
                ForceChangeState(idle);
                break;
            case AIStateResult.Patrol:
                ForceChangeState(patrol);
                break;
            case AIStateResult.Chase:
                ForceChangeState(chase);
                break;
            case AIStateResult.Attack:
                ForceChangeState(attack);
                break;
            case AIStateResult.Strafe:
                ForceChangeState(strafe);
                break;
            case AIStateResult.Wait:
                ForceChangeState(waitForTarget);
                break;
            case AIStateResult.MoveToStartPosition:
                ForceChangeState(runaway);
                break;

        }
    }


}
