using System;
using System.Collections;
using UnityEngine;

public class AICombatActions : MeleeAICombatActions
{
    public AICombatActions(MonoBehaviour ctx) : base(ctx) { }

    public Coroutine StartDodge(
        IDodgeMovement motor,
        Transform self,
        Transform target,
        EnemyCombatHandler combatHandler,
        Action onFinish)
    {
        return ctx.StartCoroutine(DodgeCoroutine(motor, self, target, combatHandler, onFinish));
    }

    private IEnumerator DodgeCoroutine(
        IDodgeMovement motor,
        Transform self,
        Transform target,
        EnemyCombatHandler combatHandler,
        Action onFinish)
    {
        motor.IsDodging = true;
        combatHandler.ResetDodgeChance();

        Vector3 dir = (self.position - target.position).normalized;
        motor.Dodge(dir);

        while (motor.IsDodging)
            yield return null;

        onFinish?.Invoke();
    }

    // =========================
    // SPELL
    // =========================
    public Coroutine StartSpell(
        IEmitter emitter,
        ISpellInventory inventory,
        Action onFinish)
    {
        return ctx.StartCoroutine(SpellCoroutine(emitter, inventory, onFinish));
    }

    private IEnumerator SpellCoroutine(
        IEmitter emitter,
        ISpellInventory inventory,
        Action onFinish)
    {
        inventory.TopUpCurrentItem(1);

        emitter.StartEmit();

        // Даже отклонённый каст завершаем после возврата ссылки на корутину вызывающему состоянию.
        do
        {
            yield return null;
        }
        while (emitter.IsEmitting);

        onFinish?.Invoke();
    }
}


