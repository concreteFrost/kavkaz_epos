using System;
using System.Collections;
using UnityEngine;

public class HumanoidAICombatActions : MeleeAICombatActions
{
    public HumanoidAICombatActions(MonoBehaviour ctx) : base(ctx) { }

    public Coroutine StartDodge(
        HumanoidAIMotor motor,
        Transform self,
        Transform target,
        EnemyCombatHandler combatHandler,
        Action onFinish)
    {
        return ctx.StartCoroutine(DodgeCoroutine(motor, self, target, combatHandler, onFinish));
    }

    private IEnumerator DodgeCoroutine(
        HumanoidAIMotor motor,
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
        CharacterSpellInventory inventory,
        Action onFinish)
    {
        return ctx.StartCoroutine(SpellCoroutine(emitter, inventory, onFinish));
    }

    private IEnumerator SpellCoroutine(
        IEmitter emitter,
        CharacterSpellInventory inventory,
        Action onFinish)
    {
        inventory.TopUpCurrentItem(1);

        emitter.StartEmit();

        while (emitter.IsEmitting)
            yield return null;

        onFinish?.Invoke();
    }
}


