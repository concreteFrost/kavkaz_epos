using UnityEngine;


public class EnemyBrainContext : EnemyStateContext, IEnemyCombatContext, IRangedWaitContext, IStrafeStateContext, IInterruptionContext, IMoveToTargetContext, ISpellActionContext
{

    public Animator animator;
    public ICharacterAnimator AnimatorController { get; set; }
    public ICombatMovement motor { get; set; }
    public override IAIMovement Motor => motor;
    public override IStrafeMovement CombatMovement => motor;
    public override IDodgeMovement DodgeMovement => motor;
    public override IJumpState JumpState => motor;
    public ICombatDefense defense;
    public override ICombatDefense Defense => defense;
    public override ICharacterAudio CombatVoice => audioManager;
    public HumanoidAIController controller;
    public CharacterStatsController stats;

    public IRagdollController ragdollController;

    public IHumanoidMeleeCombat combat { get; set; }
    public override IMeleeCombat Combat => combat;
    public IWeaponSetter weaponSetter { get; set; }

    public IEmitter emitter { get; set; }
    public ISpellInventory spellInventory { get; set; }

    public BaseCharacterInteractor interact;

    public bool isSpecialActionInProgress;

    //public InterruptionManager interruptionManager;


}
