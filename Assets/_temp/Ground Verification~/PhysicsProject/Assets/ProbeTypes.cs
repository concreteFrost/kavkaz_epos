using System.Collections.Generic;
using UnityEngine;
public enum CharacterType { Enemy, Player }
public enum BalanceDamageType { Normal, Blocked }
public struct DamageData { public float finalDamage, damageMultiplier, impactForce; public BalanceDamageType balanceDamageType; public object statusEffectData; }
public interface IAttackSource { Transform Source(); }
public interface IDamagable { bool HasGroundContact {get;} CharacterType CharacterType {get;} bool IsDead {get;} IShield Protection {get;} Transform GetOrigin(); void TakeDamage(DamageData d, IAttackSource s); }
public interface IShield { bool IsProtectionActive {get;} ShieldData ShieldData(); void ReduceDurability(float n); }
public class ShieldData { public float GetDefenceBonus()=>0; public float GetBreakdownPenalty()=>0; }
public class ProbeTarget : MonoBehaviour, IDamagable { public int hits; public CharacterType type; public CharacterType CharacterType=>type; public bool IsDead=>false; public bool HasGroundContact {get;set;} = true; public IShield Protection {get;set;} public Transform GetOrigin()=>transform; public void TakeDamage(DamageData d, IAttackSource s){hits++;} }
public class ProbeSource : IAttackSource { public Transform origin; public Transform Source()=>origin; }

public enum AttackOrigin
{
    left = 0,
    right = 1,
    ground = 2,
}
