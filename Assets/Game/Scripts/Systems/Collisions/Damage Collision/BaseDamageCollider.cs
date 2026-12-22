using System.Collections.Generic;
using UnityEngine;

/// <summary>Управляет окном урона, фильтрами целей, блоком щитом и применением попаданий.</summary>
public abstract class BaseDamageCollider : MonoBehaviour
{
    protected IAttackSource attackSource;
    protected Collider damageCollider;
    private Transform sourceTransform;
    private DamageData damageData;
    private AttackOrigin? attackOrigin;
    private List<CharacterType> objectsToIgnore;

    [HideInInspector] public bool attackInterrupted;
    public bool isAttackRegistered;

    protected virtual void Awake()
    {
        EnsureCollider();
        if (attackSource == null) damageCollider.enabled = false;
    }

    private void EnsureCollider()
    {
        if (damageCollider == null) damageCollider = GetComponent<Collider>();
        damageCollider.isTrigger = true;
    }

    public void Init() => DisableCollider();

    public virtual void EnableCollider(DamageData damageData, List<CharacterType> targetsToIgnore,
        IAttackSource attackSource, AttackOrigin? attackOrigin = null)
    {
        EnsureCollider();
        this.damageData = damageData;
        this.attackSource = attackSource;
        sourceTransform = attackSource?.Source();
        this.attackOrigin = attackOrigin;
        objectsToIgnore = targetsToIgnore;
        attackInterrupted = false;
        ClearHits();
        damageCollider.enabled = true;
    }

    public virtual void DisableCollider()
    {
        EnsureCollider();
        damageData = default;
        attackOrigin = null;
        attackSource = null;
        sourceTransform = null;
        objectsToIgnore = null;
        damageCollider.enabled = false;
        attackInterrupted = false;
        isAttackRegistered = false;
        ClearHits();
    }

    protected abstract void ClearHits();
    protected abstract bool TryRegisterHit(Collider other, IDamagable target);
    protected virtual void HandleEnvironmentHit() { }

    protected virtual void HandleCollision(Collider other)
    {
        if (attackInterrupted) return;
        if (!TryGetDamagable(other, out var target))
        {
            HandleEnvironmentHit();
            return;
        }

        if (IsAttackOwner(target)) return;
        if (NotInTargetList(target)) return;
        if (attackOrigin == AttackOrigin.ground && !target.HasGroundContact) return;
        if (!TryRegisterHit(other, target)) return;

        if (target.Protection != null && target.Protection.IsProtectionActive && IsFacingTarget(target))
        {
            DamageData blockedDamage = new DamageData();
            blockedDamage.damageMultiplier = damageData.damageMultiplier;
            blockedDamage.balanceDamageType = BalanceDamageType.Blocked;
            blockedDamage.statusEffectData = damageData.statusEffectData;
            blockedDamage.impactForce = damageData.impactForce;
            blockedDamage.finalDamage = damageData.finalDamage
                * (1f - target.Protection.ShieldData().GetDefenceBonus(target.Protection.IsBroken));

            target.Protection.ReduceDurability(target.Protection.ShieldData().GetBreakdownPenalty());
            ApplyDamage(target, blockedDamage);
            return;
        }

        ApplyDamage(target, damageData);
    }

    protected virtual void ApplyDamage(IDamagable target, DamageData data)
    {
        if (target.IsDead) return;
        target.TakeDamage(data, attackSource);
        isAttackRegistered = true;
    }

    protected bool TryGetDamagable(Collider other, out IDamagable target)
    {
        target = other.GetComponent<IDamagable>();
        return target != null;
    }

    /// <summary>Проверяет, принадлежит ли цель самому источнику атаки.</summary>
    private bool IsAttackOwner(IDamagable target)
    {
        return sourceTransform != null && target.GetOrigin().IsChildOf(sourceTransform);
    }

    protected bool NotInTargetList(IDamagable target)
    {
        if (objectsToIgnore == null || objectsToIgnore.Count == 0) return false;
        return objectsToIgnore.Contains(target.CharacterType);
    }

    private bool IsFacingTarget(IDamagable target)
    {
        Vector3 toTarget = (target.GetOrigin().position - attackSource.Source().position).normalized;
        Vector3 targetForward = target.GetOrigin().forward;
        float angle = Vector3.Angle(-toTarget, targetForward);
        return angle < 45f;
    }
}
