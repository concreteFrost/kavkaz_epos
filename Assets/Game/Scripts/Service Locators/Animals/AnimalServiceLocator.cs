using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterFootstepProvider), typeof(UniqueId))]
public abstract class AnimalServiceLocator<T> : MonoBehaviour where T : BaseAIContext
{
    [SerializeField, Tooltip("Постоянный идентификатор животного для сохранения позиции.")]
    protected UniqueId uniqueId;
    public string uid => uniqueId != null ? uniqueId.uniqueId : null;

    [Header("Навигация и движение")]
    [SerializeField] protected NavMeshAgent agent;
    [SerializeField] protected AnimalMotor motor;

    [Header("Анимация")]
    [SerializeField] private Animator animator;
    [SerializeField] protected AnimalAnimatorController animatorController;
    [SerializeField, Tooltip("Необязательный компонент взгляда для животных с настроенными костями головы.")]
    private AnimalAnimatorLookAt lookAt;

    [Header("Кости и сокеты")]
    [SerializeField] protected AnimalBoneSocket boneSocket;

    [Header("Аудио")]
    [SerializeField] protected CharacterAudioManager audioController;

    [Header("Мозг")]
    [SerializeField] protected BaseAnimalBrain<T> brain;

    [Header("Система зрения")]
    [SerializeField] protected EnemyFOVController fovController;

    [Header("Статы и урон")]
    public CharacterStatsController statsManager;
    public CharacterStatsModifier statsModifier;
    [SerializeField] private CharacterEffectVisualizer visualizer;
    [SerializeField] protected AnimalDamageController damageController;
    public AnimalLifecycle lifecycle;
    [SerializeField] private AiHealthUI healthUI;

    [Header("Очки")]
    [SerializeField, Tooltip("Необязательная награда опытом за убийство. У мирных животных не назначается.")]
    private PointsEmitter pointsEmitter;

    [Header("Лут")]
    [SerializeField] private CharacterLootDistributer distributer;

    protected AgentController agentController;

    protected abstract T Context();

    private bool isInitialized;

    protected virtual bool CanInit() => true;
    protected virtual void InitBehaviour() { }
    protected virtual void InitAdditionalComponents(T context) { }

    private void AgentInit()
    {
        agentController = new AgentController(agent, autoTraverseOffMeshLink: true);
    }
    public virtual void Init()
    {
        if (isInitialized) return;

        if (agent == null || motor == null || animator == null || animatorController == null || brain == null)
        {
            Debug.LogError("Назначьте ссылки на компоненты животного в AnimalServiceLocator.", this);
            return;
        }

        if (!CanInit()) return;
        if (statsManager != null && statsManager.statsSO == null)
        {
            Debug.LogError("Назначьте данные статов животного.", this);
            return;
        }

        if ((statsModifier != null || damageController != null || lifecycle != null) &&
            (statsManager == null || statsModifier == null || damageController == null || lifecycle == null || audioController == null))
        {
            Debug.LogError("Для получения урона назначьте статы, модификатор статов, урон, жизненный цикл и аудио животного.", this);
            return;
        }

        AgentInit();
        animatorController.Init(animator, motor);
        if (boneSocket != null) boneSocket.Init();
        StatsInit();
        motor.Init(agentController, statsManager, damageController);
        if (lookAt != null) lookAt.Init(animator, motor, damageController);
        DamageInit();
        InitBehaviour();
        T context = Context();
        brain.Init(context, damageController);
        InitAdditionalComponents(context);
        isInitialized = true;
    }

    private void StatsInit()
    {
        if (statsManager == null) return;

        statsManager.Init();
        if (statsModifier != null)
            statsModifier.Init(statsManager, visualizer, damageController);
        if (healthUI != null)
            healthUI.Init(statsManager);
    }

    private void DamageInit()
    {
        if (damageController == null) return;

        damageController.Init(transform, statsManager, statsModifier, animatorController, audioController, healthUI);
        lifecycle.Init(damageController, statsManager, statsModifier, audioController, pointsEmitter, distributer, brain, motor, agentController, animatorController, transform, fovController);
    }
}
