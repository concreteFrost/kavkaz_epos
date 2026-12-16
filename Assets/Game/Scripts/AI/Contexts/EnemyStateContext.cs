using UnityEngine;

/// <summary>Зависимости состояний, общих для людей и животных.</summary>
public abstract class EnemyStateContext : BaseAIContext, IIdleStateContext, IPatrolStateContext, IChaseStateContext, IWaitForTargetContext, IReturnHomeContext, IEnemyCombatContext, ISpellActionContext, IBallistaIdleContext, IStrafeStateContext
{
    public Vector3 permamentPosition { get; set; }
    public Vector3 permamentForward { get; set; }
    public IAINavigation agentController { get; set; }
    public IEnemyPerception fov { get; set; }
    public IDamagable damageController { get; set; }
    public EnemyStateTracker stateTracker;
    public virtual IEmitter emitter { get; set; }
    public virtual ISpellInventory spellInventory { get; set; }
    public IEnemyNotifier notifierManager { get; set; }
    public ICharacterAudio audioManager { get; set; }

    public abstract IAIMovement Motor { get; }
    public abstract IMeleeCombat Combat { get; }
    public IStrafeMovement combatMovement;
    public IDodgeMovement dodgeMovement;
    public IJumpState jumpState;
    public virtual IStrafeMovement CombatMovement => combatMovement;
    public virtual IDodgeMovement DodgeMovement => dodgeMovement;
    public virtual IJumpState JumpState => jumpState;
    public virtual ICombatDefense Defense => null;
    public virtual ICharacterAudio CombatVoice => null;
    public virtual ISpecialActionAnimator SpecialActionAnimator => null;
    public EnemyIdleHandler IdleHandler => stateTracker.idleHandler;
    public EnemyCombatHandler CombatHandler => stateTracker.combatHandler;
    public EnemyPatrolHandler PatrolHandler => stateTracker.patrolHandler;
    public EnemyChaseHandler ChaseHandler => stateTracker.chaseHandler;
    public EnemyStrafeHandler StrafeHandler => stateTracker.strafeHandler;
    public float StationaryChance => stateTracker.phaseController.CurrentPhase.stationaryChance;
    public EnemyWaitForTargetHandler WaitHandler => stateTracker.waitForTargetHandler;
}
