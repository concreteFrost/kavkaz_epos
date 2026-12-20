using UnityEngine;
public class AnimalFriendlyBrain : BaseAnimalBrain<AnimalFriendlyBrainContext>
{
    [SerializeField, Tooltip("Состояние покоя")]
    private AIState<AnimalFriendlyBrainContext> idle;
    [SerializeField, Tooltip("Состояние прогулки")]
    private AIState<AnimalFriendlyBrainContext> patrol;

    protected override IAIState IdleState() => idle;



    public override void Init(AnimalFriendlyBrainContext context, IDamagable damageController = null)
    {
        if (idle != null) idle.Init(context);
        if (patrol != null) patrol.Init(context);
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
                if (patrol != null) ForceChangeState(patrol);
                break;

        }
    }

}

