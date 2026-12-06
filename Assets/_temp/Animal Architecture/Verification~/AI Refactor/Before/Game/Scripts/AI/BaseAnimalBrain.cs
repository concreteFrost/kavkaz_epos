using UnityEngine;

public abstract class BaseAnimalBrain<T> : AIBrain
{

    protected readonly AIStateMachine stateMachine = new AIStateMachine();
    private bool isInitialized;
    private bool isPaused;
    private IDamagable damageController;

    /// <summary>Передаёт назначенным состояниям контекст и запускает поведение с состояния покоя.</summary>
    public virtual void Init(T context, IDamagable damageController = null)
    {
        this.damageController = damageController;
        if (IdleState() == null)
        {
            Debug.LogError("Назначьте состояние Idle в компоненте AnimalBrain.", this);
            return;
        }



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
        if (!isInitialized || isPaused) return;
        if (damageController != null && (damageController.IsDead || damageController.IsDamaged || damageController.IsKnockedOut)) return;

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
            ForceStop();
        else
            SetInitialState();
    }

    /// <summary>Переводит животное в назначенное состояние покоя.</summary>
    public override void SetInitialState() => ForceChangeState(IdleState());

    /// <summary>Прерывает выполнение состояния и освобождает его ресурсы.</summary>
    public override void ForceStop() => stateMachine.ForceExit();

    /// <summary>Запускает переданное состояние, если ИИ инициализирован, включён и выполняет поведение без паузы.</summary>
    public override void ForceChangeState(IAIState state)
    {
        if (!isInitialized || !isActiveAndEnabled || isPaused || state == null) return;
        if (damageController != null && damageController.IsDead) return;

        stateMachine.ChangeState(state);


    }
}
