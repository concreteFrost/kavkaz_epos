using UnityEngine;


public class BaseEnemyMixedCombatState<TContext> : BaseEnemyCombatState<TContext, IEnemyCombatContext> where TContext : IEnemyCombatContext
{
    protected override void CancelRangedAttack() => context.emitter?.EndEmit();


    IEmitter emitter;
    ISpellInventory spellInventory;

    public override void Enter()
    {
        base.Enter();

        var currentTarget = context.fov.currentTarget;
        if (currentTarget != null)
            distanceToTarget = Vector3.Distance(context.self.position, currentTarget.GetOrigin().position);

        combatMode = combatHandler.DecideCombatMode(distanceToTarget);
    }

    public override void Init()
    {


        emitter = context.emitter;
        spellInventory = context.spellInventory;

    }

    public override void HandleAttack(Transform target)
    {
        
        if (combatMode == CombatMode.Melee)
        {

            if (usePowerAttack)
            {       
                combatCoroutine = combatActions.StartPowerAttack(combatController, combatHandler, FinishCombatAction);
                if (audioManager != null) TryPlayVoice(audioManager.PlayPowerAttack);
            }            
                
            else
            {
                int punchesCount = combatHandler.GetPunchesCount();
                combatCoroutine = combatActions.StartMelee(combatController, punchesCount, CanStartComboAttack, FinishCombatAction);
                if (audioManager != null) TryPlayVoice(audioManager.PlayAttack);
            }

          
            return;

        }

        if (combatMode == CombatMode.Magic)
        {
            if (!spellInventory.TrySelectRandomSpell())
            {
                // Без доступных заклинаний сближаемся для ближнего боя со следующего обновления.
                combatMode = CombatMode.Melee;
                return;
            }


            combatCoroutine = combatActions.StartSpell(emitter, spellInventory, FinishCombatAction);
        }

       
    }

    public override void HandleCooldown()
    {
        if (combatMovement == null)
        {
            motor.StopMovement();
            return;
        }
        if (target == null || context.damageController.IsDamaged || motor.StopMove)
        {
            combatMovement.StopStrafe();
            return;
        }

        // Во время паузы обходим цель; повторный запуск нужен только после завершения текущего отрезка.
        combatMovement.SetStrafe(true);
        if (combatMovement.strafeCoroutine == null)
            combatMovement.StartStrafe(self, target);
    }

    protected override void FinishCooldown()
    {
        // Корутина движения принадлежит мотору, поэтому завершение паузы останавливает её явно.
        combatMovement?.StopStrafe();
        motor.StopMovement();
        base.FinishCooldown();
    }

    public override void Exit()
    {
        combatMovement?.StopStrafe();
        base.Exit();
    }

    public override void HandleDefense(bool willDefend)
    {
        context.Defense?.SetDefense(willDefend);
    }

    public override bool ShouldExitCooldown()
    {
        return combatHandler.CanAttack();
    }

    protected override void FinishCombatAction()
    {
        base.FinishCombatAction();
        combatMode = combatHandler.DecideCombatMode(distanceToTarget);   
    }





}
