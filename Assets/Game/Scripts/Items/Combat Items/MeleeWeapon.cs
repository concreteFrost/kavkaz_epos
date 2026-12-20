using NUnit.Framework;
using System;
using UnityEngine;
using Zenject;

[System.Serializable]
public class MeleeData
{
    public WeaponSO barehandsData;

    public WeaponDamageCollider leftDamageCollider;
    public WeaponDamageCollider rightDamageCollider;
    [Tooltip("Необязательная сфера удара по земле у основания персонажа, дочерняя корню без привязки к костям.")]
    public BaseDamageCollider groundDamageCollider;

    [HideInInspector] public BaseDamageCollider current;

    public void Init(MeleeData data, IWeapon weapon, Transform source)
    {
        this.barehandsData = data.barehandsData;

        this.leftDamageCollider = data.leftDamageCollider;
        this.rightDamageCollider = data.rightDamageCollider;
        this.groundDamageCollider = data.groundDamageCollider;
        this.groundDamageCollider?.Init();

        this.leftDamageCollider.Init();
        this.leftDamageCollider.SetWeaponData(weapon);
        //this.leftDamageCollider.SetDamageSource(source);

        this.rightDamageCollider.Init();
        this.rightDamageCollider.SetWeaponData(weapon);
        //this.rightDamageCollider.SetDamageSource(source);
    
    }

    public void SetCurrentCollider(WeaponAttack attack)
    {
        current = attack.attackOrigin switch
        {
            AttackOrigin.left => leftDamageCollider,
            AttackOrigin.right => rightDamageCollider,
            AttackOrigin.ground => groundDamageCollider,
            _ => null
        };
    }

    public void PerformAttack(DamageData damageData ,IAttackSource attackSource, AttackOrigin attackOrigin)
    {
        if (current == null) return;
        current.EnableCollider(damageData, attackSource.TargetsToIgnore, attackSource, attackOrigin);
    }

    public void CancelAttack()
    {
        if (current == null) return;

        current.DisableCollider();
    }

}

public class MeleeWeapon : IWeapon
{

    WeaponAudioManager audioManager;
    private WeaponSO weaponSO;
    private MeleeData meleeData;

    private WeaponAttack currentAttack;
    private AttackSO attackSetOverride;

    public WeaponAttack GetPowerAttack(WeaponAttack attack) => currentAttack = attack;
    

    int currentAttackIndex = 0;

    #region IWeapon Contract

    private WeaponData data;
    public CombatItemData GetItemData() => data;
    public string InstanceID() => string.Empty;
    public IInteractor Owner { get; set; }
    public bool IsBreakdownEnabled { get; set; } = true;
    public bool IsBroken => false;

    public WeaponSO WeaponData() => weaponSO;
    public AttackSO AttackSet => attackSetOverride != null ? attackSetOverride : weaponSO?.attackSet;
    public void OverrideAttackSet(AttackSO attackSet) => attackSetOverride = attackSet;

    public WeaponAttack CurrentAttack() => currentAttack;

    public void SetCurrentAttack(WeaponAttack attack) => currentAttack = attack;

    public float GetDurability() => 100f; // заглушка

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


    public void Init(MeleeData meleeData,IInteractor owner, GameObject source)
    {
        this.weaponSO = meleeData.barehandsData;
        this.Owner = owner;

        audioManager = new WeaponAudioManager(source);

        this.meleeData = new MeleeData();
        this.meleeData.Init(meleeData, this, this.Owner.AttackSource.Source());

        data = new WeaponData()
        {
            itemSO = weaponSO,
            instanceId = Guid.NewGuid().ToString(),
            durability = 100,
            WeaponLevel = 1
        };

    }

    public void PlaySwing()
    {
        audioManager.PlaySwing(weaponSO.swingEvent);
    }

    public void CancelAttack()
    {
        meleeData.CancelAttack();
    }

    public void PerformAttack()
    {

        if (currentAttack == null)
        {
            Debug.Log("no current attack assigned");
            return;

        }

        var baseWeaponDamage = WeaponData().GetBaseDamage();
        var ownerStrengthMultiplier = Owner.StatsController.Strength.CurrentMax;

        //DamageData damageData = new DamageData()
        //{
        //    damageMultiplier = currentAttack.GetFinalDamage(baseWeaponDamage, ownerStrengthMultiplier),
        //    balanceDamageType = currentAttack.damageData.balanceDamageType,
        //    impactForce = currentAttack.damageData.impactForce,
        //    statusEffectData = currentAttack.damageData.statusEffectData

        //};
        DamageData damageData = currentAttack.damageData;
        damageData.damageMultiplier = AttackComboFormula.GetDamageMultiplier(currentAttack == AttackSet.powerAttack);
        damageData.SetFinalDamage(baseWeaponDamage, ownerStrengthMultiplier);
        meleeData.SetCurrentCollider(currentAttack);
        meleeData.PerformAttack(damageData, Owner.AttackSource, currentAttack.attackOrigin);
    }

    #region Unused IWeapon Contract Methods

    public void ReduceDurability(float amount)
    {
        //без имплементации
    }

    public void IncreaseDurability(float amount)
    {

    }

    public void AssignToOwner(IInteractor source)
    {
        //без имплементации
    }

    public void SetBreakdownEnabled(bool isEnabled)
    {
       //
    }

    public void SetEquiped(bool equiped)
    {

    }


    #endregion



}
