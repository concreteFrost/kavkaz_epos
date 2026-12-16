using UnityEngine;

public abstract class BaseAnimalBrain<T> : AIBrain where T : BaseAIContext
{

    protected readonly AIStateMachine stateMachine = new AIStateMachine();
    private bool isInitialized;
    private bool isPaused;
    private IDamagable damageController;

    protected T context;

    /// <summary>Сохраняет контекст и подготавливает ИИ к активации при приближении игрока.</summary>
    public virtual void Init(T context, IDamagable damageController = null)
    {
        this.context = context;
        this.damageController = damageController;
        if (IdleState() == null)
        {
            Debug.LogError("Назначьте состояние Idle в компоненте AnimalBrain.", this);
            return;
        }



        stateMachine.ForceExit();
        isPaused = false;
        isInitialized = true;
        SetActivated(false);
        playerLocator = FindAnyObjectByType<PlayerServiceLocator>();
    }

    /// <summary>Восстанавливает состояние покоя при включении уже активированного ИИ.</summary>
    protected virtual void OnEnable()
    {
        if (isActivated) SetInitialState();
    }

    /// <summary>Прерывает текущее состояние при выключении компонента.</summary>
    protected virtual void OnDisable() => ForceStop();

    /// <summary>Выполняет текущее состояние и обрабатывает запрошенный им переход.</summary>
    private void Update()
    {
        if (!isInitialized || isPaused) return;
        if (damageController != null && (damageController.IsDead || damageController.IsDamaged || damageController.IsKnockedOut)) return;

        if (!isActivated)
        {

            TrackActivation(context.self.position);
            return;
        }

        RunStates();
    }

    protected abstract void RunStates();
    protected abstract IAIState IdleState();

    /// <summary>Приостанавливает поведение или возобновляет его с состояния покоя.</summary>
    public override void SetPaused(bool paused)
    {
        if (isPaused == paused) return;

        isPaused = paused;
        if (paused)
            stateMachine.ForceExit();
        else if (isActivated)
            SetInitialState();
    }

    /// <summary>Переводит животное в назначенное состояние покоя.</summary>
    public override void SetInitialState() => ForceChangeState(IdleState());

    /// <summary>Прерывает состояние, освобождает его ресурсы и сбрасывает активацию.</summary>
    public override void ForceStop()
    {
        stateMachine.ForceExit();
        isPaused = false;
        isActivated = false;
    }

    /// <summary>Запускает переданное состояние, если ИИ инициализирован, включён и выполняет поведение без паузы.</summary>
    public override void ForceChangeState(IAIState state)
    {
        if (!isInitialized || !isActiveAndEnabled || isPaused || state == null) return;
        if (damageController != null && damageController.IsDead) return;

        stateMachine.ChangeState(state);


    }
}
