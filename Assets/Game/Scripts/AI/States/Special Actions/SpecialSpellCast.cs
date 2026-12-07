using System.Collections;
using UnityEngine;

public class SpecialSpellCast : BaseAISpecialMove
{
    IAIMovement motor;
    IEmitter emitter;
    ISpellInventory spellInventory;
    public SpellProjectileSO specialSpell;

    private ItemSO lastSpell;

    Coroutine coroutine;

    AICombatActions combatActions;

    float spawnStartTime = 0;
    [SerializeField] float minSpawnStartTime=0.3f;
    [SerializeField] float maxSpawnStartTime=0.7f;

    public override void Enter()
    {
       
        base.Enter();

        if (combatActions == null)
        {
            combatActions = new AICombatActions(this);
        }

        spellInventory = context.spellInventory;
        emitter = context.emitter;
        lastSpell = spellInventory.CurrentItem.itemSO;

        spellInventory.CurrentItem.itemSO = specialSpell;
        motor = context.Motor;

        coroutine = null;

        spawnStartTime =  Random.Range(minSpawnStartTime, maxSpawnStartTime);   


    }

    public override AIStateResult Run()
    {
        if (isFinished)
            return AIStateResult.Chase;

        if (coroutine == null)
        {
            
            coroutine = StartCoroutine(StartEmitWithDelay());
        }
          

        return AIStateResult.None;
    }


    public override void Exit()
    {
        spellInventory.CurrentItem.itemSO = lastSpell;

        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }

        base.Exit();

    }

    IEnumerator StartEmitWithDelay()
    {
        motor.StopMovement();
        yield return new WaitForSeconds(spawnStartTime);
        combatActions.StartSpell(emitter, spellInventory, () => isFinished = true);
    }
}
