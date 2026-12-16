using System.Collections;
using UnityEngine;

/// <summary>Выбирает специальное заклинание и выполняет его с задержкой подготовки.</summary>
public class SpecialSpellCast : BaseAISpecialMove
{
    [Tooltip("Отдельный сценарий площадной магии босса. Обычные заклинания выбираются из инвентаря в боевом состоянии.")]
    public SpellProjectileSO specialSpell;

    [SerializeField] private float minSpawnStartTime = 0.3f;
    [SerializeField] private float maxSpawnStartTime = 0.7f;

    private IAIMovement motor;
    private IEmitter emitter;
    private ISpellInventory spellInventory;
    private SpellProjectileSO lastSpell;
    private Coroutine coroutine;
    private AICombatActions combatActions;
    private float spawnStartTime;

    public override void Enter()
    {
        base.Enter();
        if (combatActions == null)
            combatActions = new AICombatActions(this);

        motor = context.Motor;
        emitter = context.emitter;
        spellInventory = context.spellInventory;
        lastSpell = spellInventory.CurrentItem?.itemSO as SpellProjectileSO;
        coroutine = null;

        if (specialSpell == null)
        {
            Debug.LogError("Назначьте заклинание для SpecialSpellCast.", this);
            isFinished = true;
            return;
        }

        spellInventory.SelectSpell(specialSpell);
        spawnStartTime = Random.Range(minSpawnStartTime, maxSpawnStartTime);
    }

    public override AIStateResult Run()
    {
        if (isFinished) return AIStateResult.Chase;

        if (coroutine == null)
            coroutine = StartCoroutine(StartEmitWithDelay());

        return AIStateResult.None;
    }

    public override void Exit()
    {
        base.Exit();
        emitter?.EndEmit();
        coroutine = null;

        if (lastSpell != null)
            spellInventory.SelectSpell(lastSpell);
    }

    private IEnumerator StartEmitWithDelay()
    {
        motor.StopMovement();
        yield return new WaitForSeconds(spawnStartTime);
        combatActions.StartSpell(emitter, spellInventory, () => isFinished = true);
    }
}
