using System.Collections.Generic; using UnityEngine;
public enum AttackOrigin { left,right,ground }
public class WeaponAttack {public GameObject hitVfxPrefab;public AttackOrigin attackOrigin;public AudioReference overrideAudioEvent;}
public struct AudioReference {public bool IsNull=>true;}
public class AttackSO {public List<WeaponAttack> attackList=new List<WeaponAttack>();public WeaponAttack powerAttack;}
public interface IMeleeCombat {} public interface IAttackAnimationActions {} public interface IHumanoidMeleeCombat {} public interface ICombatDefense {}
public interface IDamagable {bool IsDamaged{get;} bool IsKnockedOut{get;} bool IsDead{get;}}
public class ProbeDamage : IDamagable {public bool IsDamaged=>false;public bool IsKnockedOut=>false;public bool IsDead=>false;}
public class BaseHumanoidAnimatorController {public Animator animator;public Animator Animator()=>animator;public void OverrideAttack(WeaponAttack a,string n){} }
public interface IWeaponSetter {ProbeWeapon CurrentWeapon{get;} ProbeShield ShieldWeapon{get;} Transform GetLeftHand(); Transform GetRightHand();}
public class ProbeInventory : IWeaponSetter { public ProbeWeapon weapon=new ProbeWeapon();public Transform left,right;public ProbeWeapon CurrentWeapon=>weapon;public ProbeShield ShieldWeapon=>null;public Transform GetLeftHand()=>left;public Transform GetRightHand()=>right;}
public class ProbeShield {public void PerformDefence(){}public void CancelDefence(){}}
public class ProbeWeapon {public int hits;public ProbeWeaponData data=new ProbeWeaponData();public ProbeWeaponData WeaponData()=>data;public void GetPowerAttack(WeaponAttack a){}public void SelectAttack(int i){}public void PerformAttack(){hits++;}public void CancelAttack(){}public void PlaySwing(){}}
public class ProbeWeaponData {public AttackSO attackSet=new AttackSO();}
public static class AudioEventPlayer {public static void Play3DOneShot(AudioReference a,GameObject g){} }
public class ProjectileData {} public interface IProjectile {void Init(ProjectileData d);}
public class Projectile : MonoBehaviour,IProjectile {public int resets;public void Init(ProjectileData d){}public void ResetForPool(){resets++;}}
public class ProjectileDebris : MonoBehaviour {public int resets,spawns;public void PrepareForSpawn(){}public void TrySpawn(){spawns++;}public void ResetForPool(){resets++;}}
