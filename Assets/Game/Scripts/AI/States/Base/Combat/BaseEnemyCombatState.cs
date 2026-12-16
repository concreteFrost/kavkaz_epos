using System.Collections;
using UnityEngine;

public abstract class BaseEnemyCombatState<TContext, TView> : BaseContextState<TContext, TView>
    where TContext : TView where TView : IEnemyCombatStateContext
{
    [SerializeField, Min(0f)]
    private float pathUpdateInterval;
    private float nextPathCheck;
    private Transform pathTarget;
    private bool hasCompletePath;

    protected Coroutine combatCoroutine;
    protected Coroutine cooldownCoroutine;

    protected IEnemyPerception fov;
    protected IAIMovement motor;
    protected IStrafeMovement combatMovement;

    [HideInInspector] public EnemyCombatHandler combatHandler;
    protected IAINavigation agentController;
    protected IMeleeCombat combatController;
    protected AICombatActions combatActions;

    protected Transform self;
    protected Transform target;
    protected float distanceToTarget;

    protected ICharacterAudio audioManager;

    protected CombatMode combatMode;


    protected bool usePowerAttack;

    private bool hasAttackChoice;
    private object choiceWeapon;
    private Transform choiceTarget;


    public abstract void Init();

    public override void Enter()
    {

        self = context.self;
        fov = context.fov;
        motor = context.Motor;
        combatMovement = context.CombatMovement;
        agentController = context.agentController;
        audioManager = context.CombatVoice;

        combatCoroutine = null;
        nextPathCheck = Time.time;
        pathTarget = null;
        ResetMeleeAttackChoice();
        combatHandler = context.CombatHandler;
        combatHandler.ResetCombatState();
        combatController = context.Combat;

        combatHandler.RollDefenceChance();

        if (combatActions == null)
        {
            combatActions = new AICombatActions(this);
        }



        Init();
    }

    public override AIStateResult Run()
    {
        if (fov.currentTarget == null)
            return AIStateResult.Idle;

        target = fov.currentTarget.GetOrigin();

        combatHandler.UpdateDodgeChance();
        if (combatHandler.IsStrafeBlocked())
            combatHandler.UpdateBlockStrafeTimer();

        distanceToTarget = Vector3.Distance(self.position, target.position);

        if (combatCoroutine != null)
        {
            motor.SetLockTarget(fov.currentTarget.GetAimTransform());
            combatMovement?.SetStrafe(true);
            motor.RotateToTarget(target.position);
            return AIStateResult.None;
        }

        if (combatHandler.IsChaseDistance(distanceToTarget) || !fov.IsTargetVisible())
            return AIStateResult.Chase;

        if (cooldownCoroutine == null && combatHandler.IsAttackCooldownActive)
            BeginCooldown();

        if (cooldownCoroutine != null)
        {
            motor.SetLockTarget(fov.currentTarget.GetAimTransform());
            combatMovement?.SetStrafe(true);
            motor.RotateToTarget(target.position);
            return AIStateResult.None;
        }


        combatHandler.UpdateDecideToRunTimer();

        combatMovement?.SetStrafe(false);
        motor.ResetLockTarget();
        motor.IsSprinting = combatHandler.willDecideToRun;


        if (pathTarget != target || Time.time >= nextPathCheck)
        {
            pathTarget = target;
            nextPathCheck = Time.time + pathUpdateInterval;
            hasCompletePath = agentController.HasCompletePath(self.position, target.position);
        }
        if (!hasCompletePath)
            return AIStateResult.Wait;


        return HandleCombatBehavior();
    }

    public override void Exit()
    {
        if (combatCoroutine != null)
        {
            if (!combatHandler.IsAttackCooldownActive)
                combatHandler.StartAttackCooldown();

            combatController?.ForceAttackCancel();
            CancelRangedAttack();
        }

        combatActions?.CancelMelee();
        StopAllCoroutines();
        combatCoroutine = null;
        cooldownCoroutine = null;
        ResetMeleeAttackChoice();

        HandleDefense(false);
        motor.ResetLockTarget();
        combatMovement?.SetStrafe(false);


    }

    protected virtual void CancelRangedAttack() { }

    protected void TryPlayVoice(System.Action playVoice)
    {
        if (!combatHandler.CanDoVoice)
            return;

        playVoice();
        combatHandler.StartVoiceCooldown();
    }


    public virtual AIStateResult HandleCombatBehavior()
    {
        if (context.JumpState != null && context.JumpState.IsJumping) return AIStateResult.None;

        WeaponAttack selectedAttack = null;
        bool inRange;
        if (combatMode == CombatMode.Melee)
        {
            selectedAttack = PrepareMeleeAttackChoice();
            inRange = selectedAttack != null && selectedAttack.IsInRange(distanceToTarget);
        }
        else
        {
            inRange = IsSpellInRange(distanceToTarget);
        }

        if (!inRange || !fov.IsTargetVisible())
        {
            if (combatMode == CombatMode.Melee && !NeedsApproach(selectedAttack))
                motor.StopMovement();
            else
                motor.MoveCharacter(target.position);

            HandleDefense(combatHandler.WillUseDefence());
            return AIStateResult.None;
        }

        motor.StopMovement();
        HandleDefense(false);

        AIStateResult result = GetNextDecision();
        ResetMeleeAttackChoice();
        return result;
    }



    protected abstract bool IsSpellInRange(float distance);

    protected WeaponAttack GetFirstMeleeAttack()
    {
        var attackSet = combatController?.AttackSet;
        if (attackSet == null || attackSet.attackList == null || attackSet.attackList.Count == 0)
            return null;

        return attackSet.attackList[0];
    }

    protected bool CanStartComboAttack(WeaponAttack attack)
    {
        if (attack == null || fov.currentTarget == null)
            return false;

        float distance = Vector3.Distance(self.position, fov.currentTarget.GetOrigin().position);
        return attack.IsInRange(distance);
    }

    protected bool IsFirstMeleeAttackInRange()
    {
        var attack = GetFirstMeleeAttack();
        return attack != null && attack.IsInRange(distanceToTarget);
    }

    private WeaponAttack PrepareMeleeAttackChoice()
    {
        object weapon = combatController?.AttackIdentity;
        if (choiceWeapon != weapon || choiceTarget != target)
            ResetMeleeAttackChoice();

        var firstAttack = GetFirstMeleeAttack();
        var powerAttack = combatController?.AttackSet?.powerAttack;
        if (!hasAttackChoice)
        {
            choiceWeapon = weapon;
            choiceTarget = target;
            hasAttackChoice = true;

            usePowerAttack = powerAttack != null && combatHandler.WillPowerAttack();
        }

        if (usePowerAttack &&
            (powerAttack == null || distanceToTarget < powerAttack.minAttackDistance))
            usePowerAttack = false;

        return usePowerAttack ? powerAttack : firstAttack;
    }

    private void ResetMeleeAttackChoice()
    {
        hasAttackChoice = false;
        choiceWeapon = null;
        choiceTarget = null;
        usePowerAttack = false;
    }

    private bool NeedsApproach(WeaponAttack attack)
    {
        return attack != null &&
               attack.maxAttackDistance > 0f &&
               attack.maxAttackDistance >= attack.minAttackDistance &&
               distanceToTarget > attack.maxAttackDistance;
    }

    protected virtual void FinishCombatAction()
    {

        combatCoroutine = null;
        combatHandler.StartAttackCooldown();
        combatHandler.ResetDecideRunTimer();
        BeginCooldown();
    }

    protected virtual void BeginCooldown() => cooldownCoroutine = StartCoroutine(CooldownCoroutine());




    #region Корутины

    protected IEnumerator CooldownCoroutine()
    {
        combatHandler.RollDefenceChance();
        motor.StopMovement();
        HandleDefense(combatHandler.WillUseDefence());

        yield return null;
        while (combatHandler.IsAttackCooldownActive && !ShouldExitCooldown())
        {
            HandleCooldown();
            yield return null;
        }


        FinishCooldown();
    }

    protected virtual void FinishCooldown()
    {
        combatHandler.FinishAttackCooldown();
        HandleDefense(false);
        cooldownCoroutine = null;
    }
    #endregion

    #region Абстрактные методы
    public abstract void HandleDefense(bool willDefend);
    public abstract void HandleAttack(Transform target);
    public abstract bool ShouldExitCooldown();
    public abstract void HandleCooldown();
    #endregion


    #region Виртуальные методы
    public virtual AIStateResult GetNextDecision()
    {
        switch (combatHandler.GetNextDecision(combatMovement != null, context.DodgeMovement != null))
        {
            case CombatTransition.Attack:
                if (combatMode == CombatMode.Melee)
                {
                    var attack = PrepareMeleeAttackChoice();
                    if (attack == null || !attack.IsInRange(distanceToTarget))
                        break;
                }

                HandleAttack(target);
                break;
            case CombatTransition.Dodge:
                combatCoroutine = combatActions.StartDodge(context.DodgeMovement, self, target, combatHandler, FinishCombatAction);
                break;

            case CombatTransition.Strafe:
                return AIStateResult.Strafe;
        }

        return AIStateResult.None;
    }
    #endregion
}
