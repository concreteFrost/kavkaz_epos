using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum CharacterFollowStatus { NotStarted = 0, Following = 1, Delivered = 2, WaitingForRespawn = 3, ResetPending = 4 }

/// <summary>Управляет сопровождением после подготовки зависимостей локатором животного.</summary>
public abstract class BaseCharacterFollower : MonoBehaviour, IInteractable
{
    [SerializeField, Tooltip("Состояние следования из иерархии States этого животного.")]
    private FriendlyAnimalFollowState followState;
    [SerializeField, Tooltip("Неподвижное состояние покоя после доставки.")]
    private FriendlyAnimalStationaryIdleState deliveredIdle;

    [SerializeField] private string interactionName = "Животное";
    [SerializeField] private string actionText = "Позвать";

    private AIBrain brain;
    private AnimalFriendlyBrainContext context;
    private NavMeshAgent agent;
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private PlayerLifecycle playerLifecycle;
    private static readonly HashSet<BaseCharacterFollower> activeFollowers = new HashSet<BaseCharacterFollower>();

    public CharacterFollowStatus Status { get; private set; }
    public bool IsFollowing => Status == CharacterFollowStatus.Following;
    public bool IsDelivered => Status == CharacterFollowStatus.Delivered;
    public Vector3? PendingRespawnPosition => Status == CharacterFollowStatus.WaitingForRespawn || Status == CharacterFollowStatus.ResetPending
        ? initialPosition : (Vector3?)null;
    public static bool HasActiveFollowers => activeFollowers.Count > 0;
    public bool CanFollow => context != null && isActiveAndEnabled &&
        Status == CharacterFollowStatus.NotStarted && brain.isActiveAndEnabled;

    public bool HasInteracted { get => !CanInteract(); set { } }
    public string InteractionName() => interactionName;
    public string ActionText() => actionText;
    public ItemInteractionType InteractType() => ItemInteractionType.None;
    public virtual bool CanInteract() => CanFollow;

    public virtual void Interact(IInteractor picker)
    {
        if (!CanInteract() || picker is not IPlayerInteractor player ||
            picker.LifeCycleController is not PlayerLifecycle lifecycle) return;
        StartFollowing(lifecycle, player.Motor.transform);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActiveFollowers() => activeFollowers.Clear();

    /// <summary>Получает готовые зависимости после инициализации мозга.</summary>
    public void Init(AIBrain brain, AnimalFriendlyBrainContext context, NavMeshAgent agent, IDamagable damageController)
    {
        if (this.context != null) return;
        if (brain == null || context == null || agent == null || followState == null || deliveredIdle == null)
        {
            Debug.LogError("Назначьте состояния сопровождения; зависимости передаёт локатор животного.", this);
            return;
        }
        if (!followState.transform.IsChildOf(context.self) || !deliveredIdle.transform.IsChildOf(context.self))
        {
            Debug.LogError("Состояния сопровождения должны принадлежать этому животному.", this);
            return;
        }
        if (damageController != null)
        {
            Debug.LogError("Для сопровождения используйте мирное животное без боевого контроллера урона.", this);
            return;
        }
        this.brain = brain;
        this.context = context;
        this.agent = agent;
        initialPosition = context.self.position;
        initialRotation = context.self.rotation;
        followState.Init(context);
        deliveredIdle.Init(context);
        followState.FinalDestinationReached += OnFinalDestinationReached;
    }

    protected virtual void OnEnable()
    {
        if (context == null) return;
        followState.FinalDestinationReached -= OnFinalDestinationReached;
        followState.FinalDestinationReached += OnFinalDestinationReached;
        if (Status == CharacterFollowStatus.ResetPending)
        {
            ResetFollowing();
        }
        else if (IsFollowing || Status == CharacterFollowStatus.WaitingForRespawn)
        {
            if (Status == CharacterFollowStatus.WaitingForRespawn) brain.SetPaused(true);
            else
            {
                activeFollowers.Add(this);
                ChangeState(followState);
            }
        }
        else if (IsDelivered)
        {
            if (followState.IsMovingToFinalDestination) ChangeState(followState);
            else ChangeState(deliveredIdle);
        }
    }

    protected virtual void OnDisable()
    {
        if (followState != null) followState.FinalDestinationReached -= OnFinalDestinationReached;
        if (context != null && Status != CharacterFollowStatus.NotStarted && brain != null)
        {
            if (Status == CharacterFollowStatus.WaitingForRespawn || Status == CharacterFollowStatus.ResetPending)
                brain.SetPaused(true);
            else brain.ForceStop();
        }
    }

    protected virtual void OnDestroy()
    {
        UnsubscribePlayer();
        if (followState != null) followState.FinalDestinationReached -= OnFinalDestinationReached;
        activeFollowers.Remove(this);
    }

    public void StartFollowing(PlayerLifecycle lifecycle, Transform target)
    {
        if (!CanFollow || lifecycle == null || target == null) return;
        playerLifecycle = lifecycle;
        playerLifecycle.PlayerDied += OnPlayerDied;
        playerLifecycle.Respawned += ResetFollowing;
        followState.SetTarget(target);
        ChangeState(followState);
        Status = CharacterFollowStatus.Following;
        activeFollowers.Add(this);
    }

    /// <summary>Останавливает движение после прибытия; завершением квеста занимается триггер.</summary>
    public void CompleteFollowing(Transform finalDestination = null)
    {
        if (!IsFollowing) return;
        UnsubscribePlayer();
        playerLifecycle = null;
        Status = CharacterFollowStatus.Delivered;
        activeFollowers.Remove(this);
        if (finalDestination != null)
        {
            followState.SetFinalDestination(finalDestination, agent.stoppingDistance);
            ChangeState(followState);
        }
        else OnFinalDestinationReached();
    }

    private void OnFinalDestinationReached()
    {
        ChangeState(deliveredIdle);
        followState.SetTarget(null);
    }

    /// <summary>Останавливает животное до респавна, не меняя его видимую позицию.</summary>
    private void OnPlayerDied()
    {
        if (!IsFollowing) return;
        brain.SetPaused(true);
        Status = CharacterFollowStatus.WaitingForRespawn;
        activeFollowers.Remove(this);
    }

    /// <summary>Возвращает исходную позицию и поведение при респавне без перезагрузки сцены.</summary>
    public void ResetFollowing()
    {
        if (!IsFollowing && Status != CharacterFollowStatus.WaitingForRespawn && Status != CharacterFollowStatus.ResetPending) return;
        Status = CharacterFollowStatus.ResetPending;
        activeFollowers.Remove(this);
        if (!isActiveAndEnabled) return;
        brain.ForceStop();
        followState.SetTarget(null);
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || !agent.Warp(initialPosition))
        {
            brain.SetPaused(true);
            Debug.LogWarning("Не удалось вернуть животное на исходную точку NavMesh.", this);
            return;
        }
        UnsubscribePlayer();
        playerLifecycle = null;
        context.self.rotation = initialRotation;
        Status = CharacterFollowStatus.NotStarted;
        activeFollowers.Remove(this);
        brain.SetActivated(true);
    }

    private void ChangeState(AIState<AnimalFriendlyBrainContext> state)
    {
        if (!brain.isActivated) brain.SetActivated(true);
        brain.ForceChangeState(state);
    }

    private void UnsubscribePlayer()
    {
        if (playerLifecycle == null) return;
        playerLifecycle.PlayerDied -= OnPlayerDied;
        playerLifecycle.Respawned -= ResetFollowing;
    }
}
