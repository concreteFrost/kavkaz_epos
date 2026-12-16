using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Переключает записи фаз персонажа и выполняет назначенные им специальные действия.</summary>
public class EnemyPhaseController : MonoBehaviour
{
    [SerializeField] private EnemyPhaseConfiguration configuration = new EnemyPhaseConfiguration();
    private HealthModel health;
    private AggressionHandler aggression;
    private CharacterLifecycle lifecycle;
    private int currentPhaseIndex = -1;
    private bool isFightActive;
    private float nextSpecialActionTime = float.PositiveInfinity;
    private readonly Dictionary<BaseAISpecialMove, ActionRuntime> actions = new Dictionary<BaseAISpecialMove, ActionRuntime>();
    private readonly List<ActionRuntime> phaseActions = new List<ActionRuntime>();

    public sealed class ActionRuntime
    {
        public EnemyPhaseSpecialAction settings;
        public BaseAISpecialMove specialMove;
        internal float readyAt;
        internal int lastExecutionPhase = -1;
        internal bool isProcessing;
    }

    public EnemyPhaseConfiguration Configuration => configuration;
    public EnemyPhaseProfileSO InitialPhase => configuration.phases.Count > 0 ? configuration.phases[0].profile : null;
    public EnemyPhaseProfileSO CurrentPhase => CurrentEntry?.profile;
    public EnemyPhaseEntry CurrentEntry => currentPhaseIndex >= 0 ? configuration.phases[currentPhaseIndex] : null;
    public event Action PhaseChangeRequested;
    public event Action<EnemyPhaseProfileSO> PhaseChanged;
    public event Action FightEnded;

    /// <summary>Получает профиль и сценовые привязки один раз перед инициализацией созданного персонажа.</summary>
    public void Configure(EnemyPhaseConfiguration value)
    {
        EndFight();
        configuration = value;
    }

    public void Init(HealthModel health, AggressionHandler aggression, CharacterLifecycle lifecycle)
    {
        EndFight();
        if (this.lifecycle != null) this.lifecycle.AliveStateChanged -= OnAliveStateChanged;
        this.health = health;
        this.aggression = aggression;
        this.lifecycle = lifecycle;
        lifecycle.AliveStateChanged += OnAliveStateChanged;
        StartFight();
    }

    private void OnAliveStateChanged(bool isAlive)
    {
        if (isAlive) StartFight();
        else EndFight();
    }

    private void StartFight()
    {
        EndFight();
        currentPhaseIndex = -1;
        if (InitialPhase == null)
        {
            Debug.LogError("Назначьте профиль хотя бы с одной фазой в EnemyPhaseController.", this);
            return;
        }
        isFightActive = true;
        if (isActiveAndEnabled) SubscribeHealth();
        SetPhase(0);
    }

    private void OnEnable()
    {
        if (health == null || !isFightActive) return;
        SubscribeHealth();
        CheckNextPhase();
    }

    private void OnDisable() => UnsubscribeHealth();
    private void OnDestroy()
    {
        if (lifecycle != null) lifecycle.AliveStateChanged -= OnAliveStateChanged;
        EndFight();
    }
    private void SubscribeHealth()
    {
        health.CurrentChanged += OnHealthChanged;
        health.Depleted += EndFight;
    }
    private void UnsubscribeHealth()
    {
        if (health == null) return;
        health.CurrentChanged -= OnHealthChanged;
        health.Depleted -= EndFight;
    }
    private void OnHealthChanged(float current) => CheckNextPhase();

    internal void CheckNextPhase()
    {
        if (!isActiveAndEnabled || !isFightActive || health == null || currentPhaseIndex < 0 || health.Current <= 0f || health.CurrentMax <= 0f) return;
        int next = currentPhaseIndex + 1;
        if (next < configuration.phases.Count && health.Current / health.CurrentMax <= configuration.phases[next].maxActivationValue)
            PhaseChangeRequested?.Invoke();
    }

    internal void ActivateNextPhase()
    {
        if (!isActiveAndEnabled || !isFightActive || health == null || health.Current <= 0f) return;
        int next = currentPhaseIndex + 1;
        if (currentPhaseIndex >= 0 && next < configuration.phases.Count) SetPhase(next);
    }

    private void SetPhase(int index)
    {
        currentPhaseIndex = index;
        aggression.SetAggression(CurrentPhase.aggression);
        PrepareActions();
        PhaseChanged?.Invoke(CurrentPhase);
        CheckNextPhase();
    }

    private void PrepareActions()
    {
        phaseActions.Clear();
        foreach (var settings in CurrentEntry.specialActions)
        {
            if (settings == null) continue;
            var move = settings.specialMove;
            if (move == null) continue;
            if (!actions.TryGetValue(move, out var runtime))
            {
                runtime = new ActionRuntime { specialMove = move, readyAt = Time.time + UnityEngine.Random.Range(settings.minCooldown, settings.maxCooldown) };
                actions.Add(move, runtime);
            }
            runtime.settings = settings;
            phaseActions.Add(runtime);
        }
        UpdateNextActionTime();
    }

    internal bool TrySelectSpecialAction(out ActionRuntime action)
    {
        action = null;
        if (!isActiveAndEnabled || !isFightActive || health.Current <= 0f || Time.time < nextSpecialActionTime) return false;
        int count = 0;
        foreach (var entry in phaseActions) if (IsAvailable(entry) && Time.time >= entry.readyAt) count++;
        if (count == 0) return false;
        int selected = UnityEngine.Random.Range(0, count);
        foreach (var entry in phaseActions)
        {
            if (!IsAvailable(entry) || Time.time < entry.readyAt || selected-- > 0) continue;
            entry.isProcessing = true;
            action = entry;
            UpdateNextActionTime();
            return true;
        }
        return false;
    }

    internal void FinishSpecialAction(ActionRuntime action, bool completed)
    {
        if (!isFightActive || action == null) return;
        action.isProcessing = false;
        if (completed) action.lastExecutionPhase = currentPhaseIndex;
        action.readyAt = Time.time + UnityEngine.Random.Range(action.settings.minCooldown, action.settings.maxCooldown);
        UpdateNextActionTime();
    }

    private bool IsAvailable(ActionRuntime action) => !action.isProcessing && action.specialMove != null && (action.settings.canRepeat || action.lastExecutionPhase != currentPhaseIndex);
    private void UpdateNextActionTime()
    {
        nextSpecialActionTime = float.PositiveInfinity;
        foreach (var entry in phaseActions) if (IsAvailable(entry) && entry.readyAt < nextSpecialActionTime) nextSpecialActionTime = entry.readyAt;
    }

    internal void EndFight()
    {
        if (!isFightActive) return;
        isFightActive = false;
        UnsubscribeHealth();
        aggression.ResetAggression();
        FightEnded?.Invoke();
        foreach (var entry in actions) if (entry.Key != null) entry.Key.OnFightEnded();
        actions.Clear();
        phaseActions.Clear();
        nextSpecialActionTime = float.PositiveInfinity;
    }
}
