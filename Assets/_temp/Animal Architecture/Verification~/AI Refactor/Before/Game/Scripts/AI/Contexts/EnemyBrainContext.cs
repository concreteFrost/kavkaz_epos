using UnityEngine;


public class EnemyBrainContext : EnemyStateContext
{

    public Animator animator;
    public HumanoidAIMotor motor;
    public override IAIMovement Motor => motor;
    public HumanoidAIController controller;
    public CharacterStatsController stats;

    public IRagdollController ragdollController;

    public IHumanoidMeleeCombat combat;
    public HumanoidWeaponSetter weaponSetter;

    public CharacterEmitter emitter;
    public CharacterSpellInventory spellInventory;

    public BaseCharacterInteractor interact;

    public bool isSpecialActionInProgress;

    //public InterruptionManager interruptionManager;


}
