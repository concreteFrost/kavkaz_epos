using UnityEngine;

public enum PlayerMode
{
    Locomotion = 0,
    Climbing = 1
}
public class PlayerActionGuards
{
    private PlayerMotor locomotion;
    private CharacterStatsController stats;
    private IDamagable damageController;
    private IClimber climbing;
    private ISpellAnimationEmitter emitter;
    private IHumanoidMeleeCombat meleeCombat;
    private CharacterConsumeController consumeController;

    PlayerMode mode;


    public PlayerActionGuards(
        PlayerMotor locomotion,
        CharacterStatsController stats,
        IDamagable damageController,
        IClimber climbing,
        ISpellAnimationEmitter emitter,
        IHumanoidMeleeCombat meleeCombat,
        CharacterConsumeController consumeController)
    {

        this.locomotion = locomotion;

        this.stats = stats;
        this.damageController = damageController;
        this.climbing = climbing;
        mode = PlayerMode.Locomotion;
        this.emitter = emitter;
        this.meleeCombat = meleeCombat;
        this.consumeController = consumeController;
    }

    public PlayerMode Mode => mode;
    public void SetMode(PlayerMode _mode) => mode = _mode;

    public bool CanUseMotor()
    {
        if (mode != PlayerMode.Locomotion) return false;

        return true;
    }

    public bool CanUseRootMotion()
    {
        if (climbing.IsClimbing) return false;

        return true;
    }

    public bool CanMove()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (locomotion.StopMove) return false;

        if (locomotion.isHighSlope) return false;

        if (damageController.IsDamaged) return false;

        if (locomotion.IsDodging) return false;

        return true;
    }

    public bool CanRotate(Vector3 input)
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (input.sqrMagnitude < 0.01f) return false;
        //if (combat.BlockRotation) return false;

        if (damageController.IsDamaged) return false;

        return true;
    }

    public bool CanJump()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (!locomotion.IsGrounded) return false;

        if (locomotion.IsJumping) return false;

        if (locomotion.StopMove) return false;

        if (damageController.IsDamaged) return false;

        if (locomotion.GroundAngle() >= locomotion.slopeLimit) return false;

        if (stats.Stamina.Current <= 0) return false;

        return true;
    }



    public bool CanDodge()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (!locomotion.IsGrounded) return false;

        if (locomotion.IsDodging) return false;

        if (damageController.IsDamaged || damageController.IsKnockedOut || damageController.IsDead) return false;

        if (locomotion.StopMove && !meleeCombat.CanCancelAttack && !emitter.CanCancelCast) return false;

        if (stats.Stamina.Current <= 0) return false;

        return true;
    }

    public bool CanSprint(bool sprintHeld)
    {
        if (!sprintHeld) return false;

        if (mode != PlayerMode.Locomotion) return false;

        if (locomotion.IsStrafing) return false;

        if (!locomotion.IsGrounded) return false;

        if (locomotion.StopMove) return false;

        if (damageController.IsDamaged) return false;

        if (stats.Stamina.Current <= 0) return false;

        Vector3 localDir = locomotion.transform.InverseTransformDirection(locomotion.moveDirection);
        bool isMovingForward = localDir.z > 0.1f;

        if (!isMovingForward) return false;

        return true;
    }

    public bool CanAttack()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (locomotion.IsDodging) return false;

        //if (!locomotion.IsGrounded) return false;

        if (stats.Stamina.Current <= 0) return false;

        if (consumeController.isConsuming) return false;

        if (emitter.IsEmitting) return false;

        return true;
    }

    public bool CanThrowWeapon()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (damageController.IsDamaged) return false;

        if (locomotion.StopMove) return false;

        if (consumeController.isConsuming) return false;

        if (!locomotion.IsGrounded) return false;


        return true;

    }

    public bool CanBlock()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (damageController.IsDamaged) return false;

        if (locomotion.StopMove) return false;

        if (stats.Stamina.Current <= 0) return false;

        if (consumeController.isConsuming) return false;


        return true;
    }

    public bool CanEmit()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (locomotion.IsDodging) return false;

        if (!locomotion.IsGrounded) return false;

        if (stats.Stamina.Current <= 0) return false;

        if (emitter.IsEmitting) return false;

        if (consumeController.isConsuming) return false;

        if (meleeCombat.IsAttacking) return false;

        return true;
    }

    public bool CanInteract()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (locomotion.StopMove) return false;

        return true;
    }

    public bool CanConsume()
    {
        if (mode != PlayerMode.Locomotion) return false;

        if (locomotion.IsDodging) return false;

        if (!locomotion.IsGrounded) return false;

        if (emitter.IsEmitting) return false;

        if (meleeCombat.IsAttacking) return false;

        if (damageController.IsDamaged) return false;

        if (consumeController.isConsuming) return false;

        return true;
    }

    public bool CanSwapSpell()
    {
        if (emitter.IsEmitting) return false;

        return true;
    }

    public bool CanSwapConsumables()
    {
        if (consumeController.isConsuming) return false;

        return true;
    }

    public bool CanEnterClimb()
    {
        if (locomotion.isGrounded) return false;

        if (climbing.IsClimbing) return false;

        if (damageController.IsDamaged) return false;

        if (damageController.IsDead) return false;

        return true;
    }

    public bool CanClimb()
    {
        if (damageController.IsDamaged) return false;

        if (damageController.IsDead) return false;

        return true;
    }

}
