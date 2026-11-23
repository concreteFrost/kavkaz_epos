using UnityEngine;

public sealed class AnimalBrain : AIBrain
{
    [Header("Поведения")]
    [SerializeField] private AIState<AnimalBrainContext> idle;
    [SerializeField, Tooltip("Состояние прогулки. Для стационарных животных поле можно оставить пустым.")]
    private AIState<AnimalBrainContext> patrol;
    [SerializeField, Tooltip("Состояние преследования. Для мирных животных поле можно оставить пустым.")]
    private AIState<AnimalBrainContext> chase;
    [SerializeField, Tooltip("Состояние атаки. Для мирных животных поле можно оставить пустым.")]
    private AIState<AnimalBrainContext> attack;

    private readonly AIStateMachine stateMachine = new AIStateMachine();
    private bool isInitialized;
    private bool isPaused;

    /// <summary>Передаёт назначенным состояниям контекст и запускает поведение с состояния покоя.</summary>
    public void Init(AnimalBrainContext context)
    {
        if (idle == null)
        {
            Debug.LogError("Назначьте состояние Idle в компоненте AnimalBrain.", this);
            return;
        }

        idle.Init(context);
        if (patrol != null) patrol.Init(context);
        if (chase != null) chase.Init(context);
        if (attack != null) attack.Init(context);

        isInitialized = true;
        SetInitialState();
    }

    /// <summary>Возвращает инициализированный ИИ в состояние покоя при включении компонента.</summary>
    private void OnEnable() => SetInitialState();

    /// <summary>Прерывает текущее состояние при выключении компонента.</summary>
    private void OnDisable() => ForceStop();

    /// <summary>Выполняет текущее состояние и обрабатывает запрошенный им переход.</summary>
    private void Update()
    {
        switch (stateMachine.CurrentState?.Run())
        {
            case AIStateResult.Idle:
                ForceChangeState(idle);
                break;
            case AIStateResult.Patrol:
                if (patrol != null) ForceChangeState(patrol);
                break;
            case AIStateResult.Chase:
                if (chase != null) ForceChangeState(chase);
                break;
            case AIStateResult.Attack:
                if (attack != null) ForceChangeState(attack);
                break;
        }
    }

    /// <summary>Приостанавливает поведение или возобновляет его с состояния покоя.</summary>
    public override void SetPaused(bool paused)
    {
        if (isPaused == paused) return;

        isPaused = paused;
        if (paused)
            ForceStop();
        else
            SetInitialState();
    }

    /// <summary>Переводит животное в назначенное состояние покоя.</summary>
    public override void SetInitialState() => ForceChangeState(idle);

    /// <summary>Прерывает выполнение состояния и освобождает его ресурсы.</summary>
    public override void ForceStop() => stateMachine.ForceExit();

    /// <summary>Запускает переданное состояние, если ИИ инициализирован, включён и выполняет поведение без паузы.</summary>
    public override void ForceChangeState(IAIState state)
    {
        if (!isInitialized || !isActiveAndEnabled || isPaused || state == null) return;

        stateMachine.ChangeState(state);
    }
}
