using System;
using UnityEngine;

/// <summary>Общая очередь ударов и завершение серий для людей и животных.</summary>
public abstract class BaseMeleeCombatController : MonoBehaviour, IMeleeCombat, IAttackAnimationActions
{
    protected IDamagable damageController;
    internal int attackIndex;
    internal float lastAttackInputTime = -10f;
    public float attackBufferTime = 0.35f;
    internal bool queuedAttack;
    private bool loopCurrentCombo;
    private bool hasStartedCombo;
    private Func<WeaponAttack, bool> comboAttackCheck;

    public event Action OnAttackEnd;
    public bool IsAttacking { get; set; }
    public bool CanCancelAttack { get; set; }
    public bool ShouldPlayAttackAudio { get; private set; } = true;
    public float AttackBufferTime { get => attackBufferTime; set => attackBufferTime = value; }
    public WeaponAttack CurrentAttack { get; private set; }
    public bool IsPowerAttack { get; private set; }
    public abstract AttackSO AttackSet { get; }
    public abstract void OverrideAttackSet(AttackSO attackSet);
    public virtual object AttackIdentity => this;

    protected abstract bool CanStartAttack();
    protected abstract void PlayAttack(WeaponAttack attack, int index, bool power);
    protected abstract void CancelHit();
    public abstract void BeginHit();
    public abstract void EndHit();
    public abstract void PlayAttackSound();

    /// <summary>Запускает необязательные частицы текущего удара в выбранной точке, отдельно от движения персонажа.</summary>
    protected void PlayHitVfx(Transform origin)
    {
        if (CurrentAttack?.fxParticles == null || origin == null || ProjectilePoolManager.Instance == null) return;
        ProjectilePoolManager.Instance.SpawnParticleEffect(CurrentAttack.fxParticles, origin.position, origin.rotation);
    }

    public void ForceAttackCancel()
    {
        CancelHit();
        ResetCombo();
    }

    public void PerformAttack(bool loopCombo = false, Func<WeaponAttack, bool> canStartComboAttack = null)
    {
        if (!CanStartAttack()) return;

        lastAttackInputTime = Time.time;
        loopCurrentCombo = loopCombo;
        comboAttackCheck = canStartComboAttack;
        if (IsAttacking)
        {
            queuedAttack = true;
            return;
        }

        StartNextAttack();
    }

    public void PerformPowerAttack()
    {
        if (!CanStartAttack() || IsAttacking) return;

        ResetCombo();
        var attack = AttackSet?.powerAttack;
        if (attack == null) return;

        CurrentAttack = attack;
        IsPowerAttack = true;
        IsAttacking = true;
        PlayAttack(attack, -1, true);
    }

    internal void StartNextAttack()
    {
        if (!CanStartAttack())
        {
            ForceAttackCancel();
            return;
        }

        var set = AttackSet;
        if (set == null || set.attackList == null || set.attackList.Count == 0) return;
        if (attackIndex >= set.attackList.Count)
        {
            if (!loopCurrentCombo)
            {
                ResetCombo();
                return;
            }
            attackIndex = 0;
        }

        var attack = set.attackList[attackIndex];
        if (comboAttackCheck != null && !comboAttackCheck(attack))
        {
            ResetCombo();
            return;
        }

        ShouldPlayAttackAudio = !loopCurrentCombo || !hasStartedCombo;
        hasStartedCombo = true;
        int index = attackIndex++;
        CurrentAttack = attack;
        IsPowerAttack = false;
        IsAttacking = true;
        PlayAttack(attack, index, false);
    }

    public void EndAttack()
    {
        if (!IsAttacking) return;
        if (!CanStartAttack())
        {
            ForceAttackCancel();
            return;
        }

        CancelHit();
        IsAttacking = false;
        OnAttackEnd?.Invoke();
        if (queuedAttack && Time.time - lastAttackInputTime <= attackBufferTime)
            TryStartNextAttackFromQueue();
        else
            ResetCombo();
    }

    public void TryStartNextAttackFromQueue()
    {
        if (!queuedAttack) return;
        queuedAttack = false;
        StartNextAttack();
    }

    public void ResetCombo()
    {
        CanCancelAttack = false;
        attackIndex = 0;
        CurrentAttack = null;
        IsPowerAttack = false;
        IsAttacking = false;
        queuedAttack = false;
        loopCurrentCombo = false;
        hasStartedCombo = false;
        ShouldPlayAttackAudio = true;
        comboAttackCheck = null;
    }
}
