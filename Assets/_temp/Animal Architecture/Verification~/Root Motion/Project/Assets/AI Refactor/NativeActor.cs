using System;
using UnityEngine;

[ExecuteAlways]
public class NativeActor : MonoBehaviour, IAttackAnimationActions, IAIMovement, IRootMotionMovement, IAnimationStats, IDamagable
{
    public Animator animator;
    public WeaponAttack attack;
    public bool activeMotion;
    public Vector3 delta;
    public int hits, sounds, spent, ended, cancelled;
    public bool StopMove { get; set; }
    public bool BlockRotation { get; set; }
    public bool IsSprinting { get; set; }
    public bool IsAttacking { get; set; }
    public bool IsDamaged { get; set; }
    public bool IsKnockedOut { get; set; }
    public bool IsDead { get; set; }
    public bool CanPlayDamagedAnimation { get; set; }
    public WeaponAttack CurrentAttack => attack;
    public bool ShouldPlayAttackAudio => true;
    public float PushStaminaPenalty => 1;
    public event Action OnAttackEnd;
    public void BeginHit() { hits++; }
    public void EndHit() { }
    public void PlayAttackSound() { sounds++; }
    public void EndAttack() { if (!IsAttacking) return; ended++; IsAttacking = false; OnAttackEnd?.Invoke(); }
    public void ForceAttackCancel() { cancelled++; IsAttacking = false; }
    public void SpendStamina(float amount) { spent++; }
    public void SetAttackMotion(Animator a, bool active) { activeMotion = active; }
    public Collider DamageCollider() => GetComponent<Collider>();
    public Transform GetOrigin() => transform;
    public Transform GetAimTransform() => transform;
    public void StopMovement() { }
    public void MoveCharacter(Vector3 p) { }
    public bool TryMoveTo(Vector3 p) => true;
    public bool TryMoveTo(Vector3 p, out float distance) { distance = 1; return true; }
    public void SetLockTarget(Transform t) { }
    public void ResetLockTarget() { }
    public void ResetSprint() { IsSprinting = false; }
    public void RotateToDirection(Vector3 p) { }
    public void RotateToTarget(Vector3 p) { }
    private void OnAnimatorMove() { if (activeMotion) delta += animator.deltaPosition; }
}

public interface IDamagable
{
    bool IsDamaged { get; }
    bool IsKnockedOut { get; }
    bool IsDead { get; }
    bool CanPlayDamagedAnimation { get; set; }
    Collider DamageCollider();
    Transform GetOrigin();
    Transform GetAimTransform();
}
public interface IPushable { bool IsPushed { get; } }
public class WeaponAttack
{
    public float staminaPenalty = 1;
    public AnimationInfoSO animationInfo = new AnimationInfoSO();
}
public class AnimationInfoSO
{
    public AnimationClip clip;
    public float animationSpeed = 1f;
    public float hitStartFrame = 0.28f, hitEndFrame = 0.46f, audioStartTime = 0.24f;
}
public class CharacterBehaviourStatsSO { public int minIdleStationary, maxIdleStationary; }
public class EnemyCombatHandler { public void ResetCombatState() { } }
public class EnemyPatrolHandler
{
    public bool HasReachedMaxWalks() => false;
    public void ResetPatrol() { }
    public float GetMaxPatrolRadius() => 5;
    public void IncrementWalks() { }
}
public enum AIStateResult { None, Idle, Patrol, Chase, Attack, Wait, MoveToStartPosition, Strafe }
public class EnemyStateContext : IIdleStateContext, IPatrolStateContext
{
    public IAIMovement Motor { get; set; }
    public IEnemyPerception fov { get; set; }
    public IEnemyNotifier notifierManager => null;
    public ICharacterAudio audioManager => null;
    public ISpecialActionAnimator SpecialActionAnimator { get; set; }
    public EnemyIdleHandler IdleHandler { get; set; }
    public EnemyCombatHandler CombatHandler { get; set; }
    public EnemyPatrolHandler PatrolHandler => null;
    public Transform self => null;
    public Vector3 permamentPosition => Vector3.zero;
    public Vector3 permamentForward => Vector3.forward;
    public IAINavigation agentController => null;
}
