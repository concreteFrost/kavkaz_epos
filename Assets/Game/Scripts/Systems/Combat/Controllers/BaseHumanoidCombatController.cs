using UnityEngine;

public class BaseHumanoidCombatController : BaseMeleeCombatController, IHumanoidMeleeCombat, ICombatDefense
{
    public IWeaponSetter inventory;
    protected BaseHumanoidAnimatorController animatorController;
    public override object AttackIdentity => inventory?.CurrentWeapon;
    public void SetDefense(bool active)
    {
        if (active) PerformBlock();
        else CancelBlock();
    }

    public bool IsWeaponed { get; set; }
    public bool IsShieldRaised { get; set; }
    public override AttackSO AttackSet => inventory?.CurrentWeapon?.AttackSet;
    private IWeapon overriddenWeapon;

    public override void OverrideAttackSet(AttackSO attackSet)
    {
        var currentWeapon = inventory?.CurrentWeapon;
        if (overriddenWeapon != currentWeapon)
            overriddenWeapon?.OverrideAttackSet(null);
        currentWeapon?.OverrideAttackSet(attackSet);
        overriddenWeapon = attackSet != null ? currentWeapon : null;
    }

    public void Init(
        IWeaponSetter combatInventory,
        BaseHumanoidAnimatorController animatorController,
        IDamagable damageController)
    {
        this.inventory = combatInventory;
        this.animatorController = animatorController;
        this.damageController = damageController;

        ResetCombo();
    }

    protected override void PlayAttack(WeaponAttack attack, int index, bool power)
    {
        var weapon = inventory.CurrentWeapon;
        if (power)
            weapon.GetPowerAttack(attack);
        else
            weapon.SelectAttack(index);
        animatorController.OverrideAttack(attack, power ? "Power_Attack" : "Attack_" + index);
    }

    public override void BeginHit()
    {
        inventory.CurrentWeapon?.PerformAttack();
        if (CurrentAttack?.fxParticles == null) return;
        Transform origin = CurrentAttack.attackOrigin switch
        {
            AttackOrigin.left => inventory.GetLeftHand(),
            AttackOrigin.right => inventory.GetRightHand(),
            AttackOrigin.ground => animatorController.Animator().transform,
            _ => null
        };
        PlayHitVfx(origin);
    }
    public override void EndHit() => inventory.CurrentWeapon?.CancelAttack();
    public override void PlayAttackSound()
    {
        if (CurrentAttack != null && !CurrentAttack.overrideAudioEvent.IsNull)
        {
            AudioEventPlayer.Play3DOneShot(CurrentAttack.overrideAudioEvent, animatorController.Animator().gameObject);
            return;
        }
        inventory.CurrentWeapon?.PlaySwing();
    }

    protected override void CancelHit() => inventory.CurrentWeapon?.CancelAttack();
    protected override bool CanStartAttack() =>
        !IsShieldRaised && !damageController.IsDamaged &&
        !damageController.IsKnockedOut && !damageController.IsDead;

    public void PerformBlock()
    {
        if (inventory.ShieldWeapon == null) return;
        inventory.ShieldWeapon.PerformDefence();
        IsShieldRaised = true;
    }

    public void CancelBlock()
    {
        IsShieldRaised = false;

        if (inventory.ShieldWeapon == null) return;
        inventory.ShieldWeapon.CancelDefence();

    }


}
