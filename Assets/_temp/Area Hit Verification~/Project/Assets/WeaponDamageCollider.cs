using UnityEngine;

public class WeaponDamageCollider : DynamicDamageCollider
{
    public IWeapon weaponData;

    public void SetWeaponData(IWeapon weapon)
    {
        weaponData = weapon;
    }

    protected override void ApplyDamage(IDamagable target, DamageData data)
    {

        base.ApplyDamage(target, data);
        weaponData.ReduceDurability(weaponData.WeaponData().GetBreakdownPenalty());
    }
}
