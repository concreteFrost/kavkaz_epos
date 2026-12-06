using UnityEngine;

public class BaseEnemyMeleeCombatState<TContext> : BaseEnemyCombatState<TContext, IEnemyCombatStateContext>
    where TContext : IEnemyCombatStateContext
{
    public override void Init() => combatMode = CombatMode.Melee;

    public override void HandleAttack(Transform target)
    {
        if (usePowerAttack)
        {
            combatCoroutine = combatActions.StartPowerAttack(combatController, combatHandler, FinishCombatAction);
            if (audioManager != null) TryPlayVoice(audioManager.PlayPowerAttack);
        }
        else
        {
            combatCoroutine = combatActions.StartMelee(combatController, combatHandler.GetPunchesCount(), CanStartComboAttack, FinishCombatAction);
            if (audioManager != null) TryPlayVoice(audioManager.PlayAttack);
        }
    }

    public override void HandleDefense(bool willDefend) => context.Defense?.SetDefense(willDefend);
    public override bool ShouldExitCooldown() => combatHandler.CanAttack();

    public override void HandleCooldown()
    {
        if (combatMovement == null)
        {
            motor.StopMovement();
            return;
        }
        float distance = Vector3.Distance(self.position, target.position);
        if (distance > 5f)
        {
            motor.StopMovement();
            return;
        }
        if (!combatMovement.CanMoveBackward)
        {
            if (combatMovement.strafeCoroutine == null)
                combatMovement.StartStrafe(self, target);
            return;
        }
        combatMovement.MoveLocal((self.position - target.position).normalized);
    }

    protected override void FinishCooldown()
    {
        if (combatMovement != null && !combatMovement.CanMoveBackward)
            combatMovement.StopStrafe();
        base.FinishCooldown();
    }
}
