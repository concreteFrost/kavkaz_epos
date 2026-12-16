using System;
using System.Collections.Generic;
using UnityEngine;
public enum CharacterType { Player, FriendlyNPC, Enemy, Object }
public enum AttackOrigin { left, right, ground }
public enum BalanceDamageType { None, Low, High, Extreme, Blocked }
public enum StatType { Health, Stamina, Knowledge }
[Serializable] public struct ItemRequirements { public StatType statType; public int minRequired; public bool CanUse(int n) => n >= minRequired; }
[Serializable] public struct StatusEffectData { public object[] effects; public object[] effectsToCancel; }
public interface IAttackSource { Transform Source(); List<CharacterType> TargetsToIgnore {get;set;} }
public interface IDamagable { bool HasGroundContact {get;} CharacterType CharacterType {get;} bool IsDead {get;} IShield Protection {get;} Transform GetOrigin(); Transform GetAimTransform(); void TakeDamage(DamageData d, IAttackSource s); }
public interface IShield { bool IsProtectionActive {get;} bool IsBroken {get;} ShieldData ShieldData(); void ReduceDurability(float n); }
public class ShieldData { public float GetDefenceBonus(bool broken) => 0; public float GetBreakdownPenalty() => 0; }
public abstract class ItemSO : ScriptableObject {
 public abstract bool IsStackable(); public abstract bool CanUse(); public abstract bool CanEquip(); public abstract bool CanAddToSlot(); public abstract bool CanRemoveFromSlot(); public abstract bool CanDestroy();
}
public class AnimationInfoSO : ScriptableObject { }
public interface IWeapon { WeaponSO WeaponData(); void ReduceDurability(float amount); }
public class WeaponSO { public float GetBreakdownPenalty() => 1; }
public static class ScriptablePaths { public const string PROJECTILE_ATTACK_PATH = "Test/Attack"; public const string PROJECTILE_INSTANCE_PATH = "Test/Instance"; }
public abstract class ProjectileMoveSO : ScriptableObject { public abstract Vector3 Move(Transform a, Transform b, IDamagable c, Vector3 d, float e, float f); }
public class SpitMoveSO : ProjectileMoveSO { public override Vector3 Move(Transform a, Transform b, IDamagable c, Vector3 d, float e, float f) => Vector3.zero; }
public class ProjectileDebris : MonoBehaviour { public void PrepareForSpawn(){} public void TrySpawn(){} public void ResetForPool(){} }
public static class AudioProbe {
 public static int starts, hits, stops, detaches, nextId;
 public static float lastState; public static bool lastFade;
 public static readonly HashSet<int> active = new HashSet<int>();
}
namespace FMOD.Studio { public struct EventInstance { public int id; public bool isValid() => AudioProbe.active.Contains(id); } }
namespace FMODUnity { [Serializable] public struct EventReference { public bool hasValue; public bool IsNull => !hasValue; } public static class RuntimeManager { public static void DetachInstanceFromGameObject(FMOD.Studio.EventInstance e){ AudioProbe.detaches++; } } }
public static class AudioEventPlayer {
 public static FMOD.Studio.EventInstance Play3D(FMODUnity.EventReference a, GameObject b, string c, float d) {
  AudioProbe.starts++; AudioProbe.lastState=d; int id=++AudioProbe.nextId; AudioProbe.active.Add(id); return new FMOD.Studio.EventInstance { id=id };
 }
 public static void SetParameter(FMOD.Studio.EventInstance a, string b, float c){ AudioProbe.hits++; AudioProbe.lastState=c; }
 public static void StopAndRelease(FMOD.Studio.EventInstance a, bool b){ AudioProbe.stops++; AudioProbe.lastFade=b; AudioProbe.active.Remove(a.id); }
}
public class ProbeTarget : MonoBehaviour, IDamagable, IAttackSource {
 public int hits; public bool dead; public float damage; public CharacterType type = CharacterType.Player;
 public bool grounded = true; public IShield shield;
 public bool HasGroundContact => grounded; public CharacterType CharacterType => type; public bool IsDead => dead; public IShield Protection => shield;
 public Transform GetOrigin() => transform; public Transform GetAimTransform() => transform;
 public void TakeDamage(DamageData d, IAttackSource s) { hits++; damage += d.finalDamage; }
 public Transform Source() => transform; public List<CharacterType> TargetsToIgnore {get;set;} = new List<CharacterType> { CharacterType.Player };
}
public class ProbeEmitter : MonoBehaviour, IEmitter {
 public ProjectileSO spell; public IDamagable target; public IAttackSource source;
 public bool IsEmitting {get;set;} public Vector3 StartingPosition()=>transform.position; public Transform Origin()=>transform;
 public IDamagable Target()=>target; public IAttackSource AttackSource()=>source; public ProjectileSO Projectile()=>spell;
 public float DamageMultiplier()=>100; public void StartEmit(){} public void Emit(){} public void EndEmit(){}
 public Coroutine EmitWithDelay(System.Collections.IEnumerator routine)=>StartCoroutine(routine);
}
