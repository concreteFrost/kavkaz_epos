using System;
using System.Collections;
using UnityEngine;

public class MeleeAICombatActions
{
    protected readonly MonoBehaviour ctx;
    private IMeleeCombat activeCombat;
    private Action activeAttackEnd;

    public void CancelMelee()
    {
        if (activeCombat != null)
            activeCombat.OnAttackEnd -= activeAttackEnd;
        activeCombat = null;
        activeAttackEnd = null;
    }
    public MeleeAICombatActions(MonoBehaviour ctx) { this.ctx = ctx; }

    public Coroutine StartMelee(
        IMeleeCombat combat,
        int punchesCount,
        Func<WeaponAttack, bool> canStartComboAttack,
        Action onFinish)
    {
        return ctx.StartCoroutine(MeleeCoroutine(combat, punchesCount, canStartComboAttack, onFinish));
    }

    private IEnumerator MeleeCoroutine(
        IMeleeCombat combat,
        int punchesCount,
        Func<WeaponAttack, bool> canStartComboAttack,
        Action onFinish)
    {
        int executed = 0;
        void OnAttackEnd() => executed++;

        CancelMelee();
        activeCombat = combat;
        activeAttackEnd = OnAttackEnd;
        combat.OnAttackEnd += activeAttackEnd;
        try
        {
            combat.PerformAttack(loopCombo: true, canStartComboAttack: canStartComboAttack);

            // Поддерживаем очередь каждый кадр: длина серии не зависит от длительности анимации.
            // После постановки последнего удара ждём его завершения, больше не пополняя очередь.
            do
            {
                if (combat.IsAttacking && executed < punchesCount - 1)
                    combat.PerformAttack(loopCombo: true, canStartComboAttack: canStartComboAttack);

                yield return null;
            }
            while (combat.IsAttacking);
        }
        finally
        {
            CancelMelee();
        }

        onFinish?.Invoke();
    }
    // Силовая атака.
    public Coroutine StartPowerAttack(
        IMeleeCombat combat,
        EnemyCombatHandler combatHandler,
        Action onFinish)
    {
        return ctx.StartCoroutine(PowerAttackCoroutine(combat, combatHandler, onFinish));
    }

    private IEnumerator PowerAttackCoroutine(
        IMeleeCombat combat,
        EnemyCombatHandler combatHandler,
        Action onFinish)
    {
        bool wasAttacking = combat.IsAttacking;
        combat.PerformPowerAttack();
        if (!wasAttacking && combat.IsAttacking)
            Debug.Log($"[{ctx.name}] Начата силовая атака.", ctx);

        yield return null;

        while (combat.IsAttacking)
            yield return null;

        // combatHandler.ResetPowerAttackChance();

        onFinish?.Invoke();
    }

}
