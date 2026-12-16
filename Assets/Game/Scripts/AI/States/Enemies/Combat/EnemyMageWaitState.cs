using UnityEngine;
using System.Collections;

public class EnemyMageWaitState : BaseContextState<EnemyBrainContext, IRangedWaitContext>
{
    EnemyWaitForTargetHandler handler;
    ISpellInventory spellInventory;
    IEmitter emitter;   
    IEnemyPerception fov;
    IAIMovement motor;
    IStrafeMovement strafeMovement;

    Coroutine castCoroutine = null;
    private EnemyPhaseController phaseController;

    public override void Init(EnemyBrainContext context)
    {
        base.Init(context);
        phaseController = context.stateTracker.phaseController;
    }

    private bool SelectPhaseSpell(float distance)
    {
        var entry = EnemyPhaseSpellSelector.Select(phaseController.CurrentPhase, distance, false);
        if (entry == null) return false;
        spellInventory.SelectSpell(entry.spell);
        return true;
    }


    public override void Enter()
    {
        handler = context.WaitHandler;
        fov = context.fov;
        motor = context.Motor;
        strafeMovement = context.CombatMovement;
        spellInventory = context.spellInventory;    
        emitter = context.emitter;  

        handler.ResetWaitState();

        motor.StopMovement();
        motor.ResetSprint();
        strafeMovement?.SetStrafe(true);
        motor.SetLockTarget(fov.currentTarget.GetAimTransform());
    }

    public override AIStateResult Run()
    {

        Transform self = context.self;

        // 1. нет цели
        if (fov.currentTarget == null)
            return AIStateResult.Idle;


        // После завершения стрейфа сбрасываем оставшееся направление анимации.
        if (strafeMovement == null || strafeMovement.strafeCoroutine == null)
            motor.StopMovement();

        if (castCoroutine != null)
            return AIStateResult.None;


        Transform target = fov.currentTarget.GetOrigin();

        var agentTypeId = context.agentController.AgentTypeId;
        bool canReach = NavAgentUtils.HasCompletePath(self.position, target.position, agentTypeId);

        if (strafeMovement != null && strafeMovement.strafeCoroutine != null && !canReach)
            return AIStateResult.None;

        if (fov.IsTargetVisible())
        {
            if (canReach)
            {
              
                return AIStateResult.Chase;
            }

            if (handler.CanAttack() && SelectPhaseSpell(Vector3.Distance(self.position, target.position)))
            {
                castCoroutine = StartCoroutine(CastCroutine());
                handler.ResetWaitState();
                return AIStateResult.None;
            }

            if (handler.ShouldReposition())
            {
                strafeMovement?.StartStrafe(self, target);
            }

            return AIStateResult.None;
        }

        handler.UpdateWaitTimer();

        if (handler.HasWaitTimerExceeded())
        {
            return AIStateResult.MoveToStartPosition;
        }

       

        return AIStateResult.None;
    }



    public override void Exit()
    {
        //fov.ResetTarget();
        strafeMovement?.StopStrafe();
        motor.StopMovement();
        motor.ResetLockTarget();
        strafeMovement?.SetStrafe(false);
        if (castCoroutine != null)
        {
            StopCoroutine(castCoroutine);
            castCoroutine = null;
            emitter.EndEmit();
        }
    }



    IEnumerator CastCroutine()
    {
        if (spellInventory.CurrentItem.quantity <= 1)
        {
            spellInventory.TopUpCurrentItem(20);
        }

        emitter.StartEmit();

        // Завершаем даже отклонённый каст после присваивания ссылки на корутину состоянию.
        do
        {
            yield return null;
        }
        while (emitter.IsEmitting);

       emitter.EndEmit();
       handler.ResetDistanceAttackTimer();
       
       castCoroutine = null;

    }
}
