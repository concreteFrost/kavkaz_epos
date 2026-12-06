using System.Collections;
using UnityEngine;

public class AnimalEnemyCombatState : AIState<AnimalEnemyBrainContext>
{
    [SerializeField, Min(0.01f), Tooltip("Интервал обновления пути при сближении в бою, в секундах.")]
    private float pathUpdateInterval = 0.2f;

    private EnemyCombatHandler handler;
    private IMeleeCombat combat;
    private MeleeAICombatActions actions;
    private Coroutine combatCoroutine;
    private Transform target;
    private Transform choiceTarget;
    private AttackSO choiceSet;
    private bool hasAttackChoice;
    private bool usePowerAttack;
    private float nextPathUpdate;

    public override void Enter()
    {
        handler = context.stateTracker.combatHandler;
        combat = context.combat;
        if (actions == null) actions = new MeleeAICombatActions(this);
        handler.ResetCombatState();
        combatCoroutine = null;
        ResetAttackChoice();
        nextPathUpdate = Time.time;
        context.motor.ResetSprint();
    }

    public override AIStateResult Run()
    {
        var currentTarget = context.fov.currentTarget;
        if (currentTarget == null || currentTarget.IsDead) return AIStateResult.Idle;
        target = currentTarget.GetOrigin();
        float distance = Vector3.Distance(context.self.position, target.position);
        handler.UpdateDodgeChance();
        if (handler.IsStrafeBlocked())
            handler.UpdateBlockStrafeTimer();

        // Начатая серия завершается до оценки обычного выхода из боевого состояния.
        if (combatCoroutine != null)
        {
            FaceTarget();
            return AIStateResult.None;
        }
        if (handler.IsChaseDistance(distance) || !context.fov.IsTargetVisible())
            return AIStateResult.Chase;

        if (handler.IsAttackCooldownActive && !handler.CanAttack())
        {
            context.motor.StopMovement();
            FaceTarget();
            return AIStateResult.None;
        }
        if (!handler.CanAttack() || handler.IsAttackCooldownActive)
            handler.FinishAttackCooldown();

        handler.UpdateDecideToRunTimer();
        context.motor.ResetLockTarget();
        context.motor.IsSprinting = handler.willDecideToRun;
        var attack = PrepareAttack(distance);
        if (attack == null)
        {
            context.motor.StopMovement();
            return AIStateResult.None;
        }
        if (!attack.IsInRange(distance))
        {
            if (distance > attack.maxAttackDistance && attack.maxAttackDistance >= attack.minAttackDistance)
            {
                if (Time.time >= nextPathUpdate)
                {
                    nextPathUpdate = Time.time + pathUpdateInterval;
                    if (!context.motor.TryMoveTo(target.position)) return AIStateResult.Wait;
                }
            }
            else context.motor.StopMovement();
            return AIStateResult.None;
        }

        context.motor.StopMovement();
        FaceTarget();
        // Боковое движение и уклонение подключаются вместе с соответствующими возможностями мотора и анимациями.
        if (handler.GetNextDecision(false, false) == CombatTransition.Attack)
        {
            if (usePowerAttack)
                combatCoroutine = actions.StartPowerAttack(combat, handler, FinishCombatAction);
            else
                combatCoroutine = actions.StartMelee(combat, handler.GetPunchesCount(), CanStartComboAttack, FinishCombatAction);
            ResetAttackChoice();
        }
        return AIStateResult.None;
    }

    private WeaponAttack PrepareAttack(float distance)
    {
        var set = combat.AttackSet;
        if (choiceTarget != target || choiceSet != set) ResetAttackChoice();
        if (set == null) return null;
        if (!hasAttackChoice)
        {
            hasAttackChoice = true;
            choiceTarget = target;
            choiceSet = set;
            usePowerAttack = set.powerAttack?.animationInfo?.clip != null && handler.WillPowerAttack();
        }
        if (usePowerAttack && distance < set.powerAttack.minAttackDistance)
            usePowerAttack = false;
        if (usePowerAttack) return set.powerAttack;
        return set.attackList != null && set.attackList.Count > 0 ? set.attackList[0] : null;
    }

    private bool CanStartComboAttack(WeaponAttack attack)
    {
        var currentTarget = context.fov.currentTarget;
        return attack != null && currentTarget != null && !currentTarget.IsDead &&
            attack.IsInRange(Vector3.Distance(context.self.position, currentTarget.GetOrigin().position));
    }

    private void FaceTarget()
    {
        context.motor.SetLockTarget(context.fov.currentTarget.GetAimTransform());
        context.motor.RotateToTarget(target.position);
    }

    private void FinishCombatAction()
    {
        combatCoroutine = null;
        handler.StartAttackCooldown();
        handler.ResetDecideRunTimer();
        context.motor.StopMovement();
    }

    private void ResetAttackChoice()
    {
        hasAttackChoice = false;
        choiceTarget = null;
        choiceSet = null;
        usePowerAttack = false;
    }

    public override void Exit()
    {
        if (combatCoroutine != null && !handler.IsAttackCooldownActive)
            handler.StartAttackCooldown();
        combat.ForceAttackCancel();
        actions.CancelMelee();
        StopAllCoroutines();
        combatCoroutine = null;
        ResetAttackChoice();
        context.motor.StopMovement();
        context.motor.ResetLockTarget();
        context.motor.ResetSprint();
    }
}
