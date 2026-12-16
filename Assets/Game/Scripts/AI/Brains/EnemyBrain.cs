using UnityEngine;



public class EnemyBrain : AIBrain
{
    EnemyBrainContext context;

    public EnemyBrainContext GetContext() => context;

    /// <summary>Создаёт контекст нужного типа для заполнения зависимостей локатором сервисов.</summary>
    public virtual EnemyBrainContext CreateContext() => new EnemyBrainContext();

    protected readonly AIStateMachine stateMachine = new AIStateMachine();

    public MonoBehaviour currentState;

    [Header("Behaviours")]
    [SerializeField] protected AIState<EnemyStateContext> idle;
    [SerializeField] private AIState<EnemyStateContext> patrol;
    [SerializeField] protected AIState<EnemyStateContext> chase;
    [SerializeField] private AIState<EnemyStateContext> attack;
    [SerializeField] private AIState<EnemyBrainContext> strafe;
    [SerializeField] private AIState<EnemyBrainContext> wait;
    [SerializeField] private AIState<EnemyBrainContext> moveToStart;
    //[SerializeField] private AIState<EnemyBrainContext> moveToInterruptor;



    private bool isPaused;
    private EnemyPhaseRunner phaseRunner;


    public virtual void Init(EnemyBrainContext context)
    {
        phaseRunner?.Disable();
        ForceStop();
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
        phaseRunner = new EnemyPhaseRunner(context, stateMachine,
            () => context.fov.currentTarget != null ? chase : idle, ForceChangeState, ForceStop);
        if (isActiveAndEnabled) phaseRunner.Enable();

        SetActivated(false);

        playerLocator = FindAnyObjectByType<PlayerServiceLocator>();
    }

    protected virtual void Update()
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

        RunStates();
    }

    /// <summary>Выполняет состояние и обрабатывает переходы общей машины состояний.</summary>
    protected virtual void RunStates()
    {
        phaseRunner.BeforeTick();
        var runningState = stateMachine.CurrentState;
        if (runningState == null)
        {
            currentState = null;
            return;
        }

        var result = runningState.Run();
        if (stateMachine.CurrentState != runningState)
        {
            currentState = stateMachine.CurrentState?.Component;
            return;
        }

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
        phaseRunner.AfterTick();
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
            phaseRunner?.Cancel();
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
        phaseRunner?.StateChanged();
    }

    public override void ForceStop()
    {
        phaseRunner?.Cancel();
        stateMachine.ForceExit();
        isPaused = false;
        isActivated = false;
    }

    private void OnEnable() => phaseRunner?.Enable();
    private void OnDisable()
    {
        phaseRunner?.Disable();
        ForceStop();
    }

    public override void SetInitialState()
    {
        if (isPaused)
            return;

        stateMachine.ChangeState(idle);
    }






}
