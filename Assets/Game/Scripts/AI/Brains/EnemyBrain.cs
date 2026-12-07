using UnityEngine;



public class EnemyBrain : AIBrain
{
    EnemyBrainContext context;

    public EnemyBrainContext GetContext() => context;

    private AIStateMachine stateMachine = new AIStateMachine();

    public MonoBehaviour currentState;

    [Header("Behaviours")]
    [SerializeField] private AIState<EnemyStateContext> idle;
    [SerializeField] private AIState<EnemyStateContext> patrol;
    [SerializeField] private AIState<EnemyStateContext> chase;
    [SerializeField] private AIState<EnemyBrainContext> attack;
    [SerializeField] private AIState<EnemyBrainContext> strafe;
    [SerializeField] private AIState<EnemyBrainContext> wait;
    [SerializeField] private AIState<EnemyBrainContext> moveToStart;
    //[SerializeField] private AIState<EnemyBrainContext> moveToInterruptor;



    private bool isPaused;


    public void Init(EnemyBrainContext context)
    {
        this.context = context;
        isPaused = false;

        idle.Init(context);
        patrol.Init(context);
        chase.Init(context);

        strafe.Init(context);
        wait.Init(context);
        moveToStart.Init(context);
        //moveToInterruptor.Init(context);

        attack.Init(context);

        SetActivated(false);

        playerLocator = FindAnyObjectByType<PlayerServiceLocator>();
    }

    void Update()
    {
        if (context == null) return;

        if (context.damageController.IsDead)
        {
            stateMachine.ForceExit();
            return;
        }

        if (isPaused)
            return;

        if (!isActivated)
        {

            TrackActivation(context.self.position);
            return;
        }

        if (stateMachine.CurrentState == null)
        {
            stateMachine.ForceExit();
            return;
        }
        // В воздухе нельзя оценивать доступность пути и менять обычное поведение.
        if (context.motor.IsJumping)
            return;

        //stateMachine.Run();

        switch (stateMachine.CurrentState.Run())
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
                stateMachine.ChangeState(wait);
                break;
            case AIStateResult.MoveToStartPosition:
                stateMachine.ChangeState(moveToStart);
                break;
                //case AIStateResult.MoveToInterruptor:
                //    stateMachine.ChangeState(moveToInterruptor);
                //    break;


        }

        currentState = stateMachine.CurrentState?.Component;
    }

    /// <summary>Приостанавливает выполнение состояний или возобновляет выбор поведения.</summary>
    public override void SetPaused(bool paused)
    {
        if (isPaused == paused)
            return;

        isPaused = paused;
        if (isPaused)
        {
            stateMachine.ForceExit();
            currentState = null;
        }
        else if (isActivated && !context.damageController.IsDead)
        {
            stateMachine.ChangeState(context.fov.currentTarget != null ? chase : idle);
        }
    }


    public override void ForceChangeState(IAIState state)
    {
        if (isPaused)
            return;

        stateMachine.ChangeState(state);
    }

    public override void ForceStop()
    {
        stateMachine.ForceExit();
        isPaused = false;
        isActivated = false;
    }

    public override void SetInitialState()
    {
        if (isPaused)
            return;

        stateMachine.ChangeState(idle);
    }






}
