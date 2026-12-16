using UnityEngine;
public interface ICharacterMovement { bool StopMove { get; set; } bool BlockRotation { get; set; } }
public interface IDodgeMovement : ICharacterMovement { bool IsDodging { get; set; } }
public interface IHumanoidMovement : IDodgeMovement {}
public interface IRootMotionMovement { void SetAttackMotion(Animator animator, bool active); }
public interface IAnimationLayerController { void FinishLayer(int layer); }
public interface IAnimationStats { void SpendStamina(float amount); }
public interface IDamagable { bool IsDamaged { get; } bool IsKnockedOut { get; } bool IsDead { get; } bool CanPlayDamagedAnimation { get; set; } bool InBlockingWindow { get; set; } }
public interface IPushable { bool IsPushed { get; } }
public interface ITargetLocker {}
public interface IAttackAnimationActions { WeaponAttack CurrentAttack { get; } bool IsAttacking { get; set; } bool CanCancelAttack { get; set; } bool ShouldPlayAttackAudio { get; } void ForceAttackCancel(); void BeginHit(); void EndHit(); void EndAttack(); void PlayAttackSound(); }
public interface IHumanoidMeleeCombat : IAttackAnimationActions {}
public class CharacterAudioManager {}
public class AnimationInfo { public float audioStartTime = 2; public float hitStartFrame = 0.2f; public float hitEndFrame = 0.5f; }
public struct AudioEvent { public bool IsNull => true; }
public class WeaponAttack { public float staminaPenalty; public AnimationInfo animationInfo = new AnimationInfo(); public AudioEvent overrideAudioEvent; }
public static class AnimatorParameters { public const int combatLayer = 2; public static int IsDodging = Animator.StringToHash("IsDodging"); }
public abstract class BaseHumanoidAnimatorController {
 protected Animator animator; protected IHumanoidMovement movement; protected IHumanoidMeleeCombat attackSource; protected IDamagable damagable;
 public virtual void Init(Animator animator, AnimatorOverrideController overrideController, CharacterAudioManager audioManager, IHumanoidMovement motor, IHumanoidMeleeCombat combatController, ITargetLocker targetLock, IDamagable damageController, IPushable pushReceiver) { this.animator = animator; movement = motor; attackSource = combatController; damagable = damageController; }
 public abstract void UpdateAnimatorParameters();
 protected void UpdateLocomotionState(IHumanoidMovement motor) { animator.SetBool(AnimatorParameters.IsDodging, motor.IsDodging); }
 protected void UpdateCombatState(IHumanoidMeleeCombat combat) {}
 protected void UpdateDamageState(IDamagable damage) {}
}
public class ProbeBody : MonoBehaviour, IHumanoidMovement, IHumanoidMeleeCombat, IDamagable, IPushable, IAnimationStats {
 public bool StopMove { get; set; } public bool BlockRotation { get; set; } public bool IsDodging { get; set; }
 public bool IsDamaged => false; public bool IsKnockedOut => false; public bool IsDead => false; public bool IsPushed => false;
 public bool CanPlayDamagedAnimation { get; set; } public bool InBlockingWindow { get; set; }
 public bool IsAttacking { get; set; } = true; public bool CanCancelAttack { get; set; }
 public bool ShouldPlayAttackAudio => false; public WeaponAttack CurrentAttack { get; } = new WeaponAttack();
 public void ForceAttackCancel() { IsAttacking = false; CanCancelAttack = false; }
 public void EndAttack() { IsAttacking = false; CanCancelAttack = false; }
 public void BeginHit() {} public void EndHit() {} public void PlayAttackSound() {} public void SpendStamina(float amount) {}
}