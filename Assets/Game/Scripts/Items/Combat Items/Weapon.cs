using System;
using UnityEngine;

public class Weapon : CombatItem, IWeapon
{
    [SerializeField] private WeaponSO weaponSO;
    private WeaponAttack currentAttack;
    private AttackSO attackSetOverride;

    [SerializeField] private WeaponDamageCollider damageCollider;
    [Tooltip("Необязательный след клинка, видимый во время нанесения удара.")]
    [SerializeField] private TrailRenderer attackTrace;
    protected WeaponAudioManager audioManager;

    int currentAttackIndex = 0;

    #region IWeapon Contract

    public WeaponSO WeaponData() => weaponSO;
    public AttackSO AttackSet => attackSetOverride != null ? attackSetOverride : weaponSO?.attackSet;
    public void OverrideAttackSet(AttackSO attackSet) => attackSetOverride = attackSet;
    public WeaponAttack CurrentAttack() => currentAttack;
    public WeaponAttack GetPowerAttack(WeaponAttack attack) => currentAttack = attack;
    public void SelectAttack(int index)
    {
        var list = AttackSet.attackList;

        if (index < 0 || index >= list.Count)
        {
            currentAttackIndex = 0;
        }
        else
        {
            currentAttackIndex = index;
        }

        currentAttack = list[currentAttackIndex];
    }
    #endregion

    public override void Init(CombatItemData data)
    {
       
        base.Init(data);
        SetAttackTrace(false, true);

        damageCollider.Init();
        damageCollider.SetWeaponData(this);

        audioManager = new WeaponAudioManager(gameObject);
       

    }

    public void PlaySwing()
    {
        audioManager.PlaySwing(weaponSO.swingEvent);
    }

    public void PerformAttack()
    {
        if (currentAttack == null || Owner == null) return;

        var weaponData = (WeaponData)data;
        float baseWeaponDamage = weaponData.GetWeaponDamageWithLevel(weaponData.WeaponLevel);
       

        var ownerStrengthMultiplier = Owner.StatsController.Strength.CurrentMax;

        DamageData damageData = currentAttack.damageData;
        damageData.damageMultiplier = AttackComboFormula.GetDamageMultiplier(currentAttack == AttackSet.powerAttack);
        if (IsBroken)
        {
            baseWeaponDamage *= weaponSO.GetBrokenDamageFraction();
            damageData.damageMultiplier = 0f;
        }
        damageData.SetFinalDamage(baseWeaponDamage,ownerStrengthMultiplier);

        damageCollider.EnableCollider(
            damageData,
            Owner.AttackSource.TargetsToIgnore,
            Owner.AttackSource,
            currentAttack.attackOrigin
        );
        SetAttackTrace(true, true);
    }



    public void CancelAttack()
    {
        damageCollider.DisableCollider();
        SetAttackTrace(false, false);
    }

    public override void SetEquiped(bool equiped)
    {
        base.SetEquiped(equiped);
        SetAttackTrace(false, true);
    }

    private void OnEnable()
    {
        if (Owner != null)
        {
            Owner.StatsController.Health.Depleted += OnHealthDepleted;
        }
    }

    private void OnDisable()
    {
        if (Owner != null)
        {
            Owner.StatsController.Health.Depleted -= OnHealthDepleted;
        }

        CancelAttack();
    }

    private void SetAttackTrace(bool emitting, bool clear)
    {
        if (attackTrace == null) return;

        if (clear) attackTrace.Clear();
        attackTrace.emitting = emitting;
    }

    public override void AssignToOwner(IInteractor target)
    {
        if (Owner != null)
        {
            Owner.StatsController.Health.Depleted -= OnHealthDepleted;
        }

        Owner = target;
        if (isActiveAndEnabled)
        {
            Owner.StatsController.Health.Depleted += OnHealthDepleted;
        }

        damageCollider.SetWeaponData(this);

        AssignParent(Owner.WeaponSetter.GetRightHand());
    }

    //Отменяет атаку когда здоровье истощено
    private void OnHealthDepleted()
    {
        CancelAttack();
    }
}
