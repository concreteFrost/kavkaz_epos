using UnityEngine;

/// <summary>Общий бой людей, животных и боссов с настройками активной фазы.</summary>
public class EnemyCombatState : BaseEnemyCombatState<EnemyStateContext, IEnemyCombatContext>
{
    private EnemyPhaseController phaseController;
    private EnemyPhaseSpell selectedSpell;
    private object selectedAttackIdentity;
    private bool hasSelectedAttackSet;
    private bool stayStationaryDuringCooldown;

    public bool IsCombatActionInProgress => combatCoroutine != null;

    public override void Init(EnemyStateContext context)
    {
        base.Init(context);
        phaseController = context.stateTracker.phaseController;
    }

    public override void Init() { }
    protected override void CancelRangedAttack() => context.emitter?.EndEmit();

    public override void Enter()
    {
        hasSelectedAttackSet = false;
        selectedAttackIdentity = null;
        base.Enter();
        combatMode = SelectCombatMode();
    }

    public override AIStateResult HandleCombatBehavior()
    {
        if (combatMode == CombatMode.Magic && !IsSpellInRange(distanceToTarget))
        {
            selectedSpell = null;
            combatMode = CombatMode.Melee;
        }
        if (combatMode == CombatMode.Melee && !PrepareAttackSet())
        {
            selectedSpell = SelectPhaseSpell(false);
            if (selectedSpell == null)
            {
                MoveToSpellRange();
                HandleDefense(false);
                return AIStateResult.None;
            }
            combatMode = CombatMode.Magic;
        }
        return base.HandleCombatBehavior();
    }

    private CombatMode SelectCombatMode()
    {
        var target = context.fov.currentTarget;
        if (target == null) { selectedSpell = null; return CombatMode.Melee; }
        distanceToTarget = Vector3.Distance(context.self.position, target.GetOrigin().position);
        selectedSpell = SelectPhaseSpell(true);
        return selectedSpell != null ? CombatMode.Magic : CombatMode.Melee;
    }

    private EnemyPhaseSpell SelectPhaseSpell(bool allowMelee) =>
        context.emitter != null && context.spellInventory != null
            ? EnemyPhaseSpellSelector.Select(phaseController.CurrentPhase, distanceToTarget, allowMelee)
            : null;

    private bool TrySelectSpell()
    {
        if (!IsSpellInRange(distanceToTarget)) return false;
        context.spellInventory.SelectSpell(selectedSpell.spell);
        return true;
    }

    protected override bool IsSpellInRange(float distance) => selectedSpell != null && selectedSpell.IsInRange(distance);

    private bool PrepareAttackSet()
    {
        if (combatController == null) return false;
        object identity = combatController.AttackIdentity;
        if (hasSelectedAttackSet && ReferenceEquals(identity, selectedAttackIdentity))
            return HasMeleeAttacks(combatController.AttackSet);

        var overrides = phaseController.CurrentPhase?.overrideAttackSets;
        int count = 0;
        if (overrides != null)
            foreach (var set in overrides) if (HasMeleeAttacks(set)) count++;

        AttackSO selected = null;
        if (count > 0)
        {
            int index = Random.Range(0, count);
            foreach (var set in overrides)
            {
                if (!HasMeleeAttacks(set) || index-- > 0) continue;
                selected = set;
                break;
            }
        }
        combatController.OverrideAttackSet(selected);
        selectedAttackIdentity = identity;
        hasSelectedAttackSet = true;
        return HasMeleeAttacks(combatController.AttackSet);
    }

    private static bool HasMeleeAttacks(AttackSO set) => set != null && set.attackList != null && set.attackList.Count > 0 && set.attackList[0] != null;

    private void ClearAttackSet()
    {
        combatController?.OverrideAttackSet(null);
        selectedAttackIdentity = null;
        hasSelectedAttackSet = false;
    }

    protected override void FinishCombatAction()
    {
        base.FinishCombatAction();
        combatMode = SelectCombatMode();
        ClearAttackSet();
    }

    public override void Exit()
    {
        combatMovement?.StopStrafe();
        base.Exit();
        ClearAttackSet();
        selectedSpell = null;
    }

    public override void HandleAttack(Transform target)
    {
        if (combatMode == CombatMode.Magic)
        {
            if (!TrySelectSpell()) { combatMode = CombatMode.Melee; return; }
            combatCoroutine = combatActions.StartSpell(context.emitter, context.spellInventory, FinishCombatAction);
            return;
        }
        if (usePowerAttack)
        {
            combatCoroutine = combatActions.StartPowerAttack(combatController, combatHandler, FinishCombatAction);
            if (audioManager != null) TryPlayVoice(audioManager.PlayPowerAttack);
        }
        else
        {
            var currPhase = phaseController.CurrentPhase;
            combatCoroutine = combatActions.StartMelee(combatController, combatHandler.GetPunchesCount(currPhase), CanStartComboAttack, FinishCombatAction);
            if (audioManager != null) TryPlayVoice(audioManager.PlayAttack);
        }
    }

    public override void HandleDefense(bool willDefend) => context.Defense?.SetDefense(willDefend);
    public override bool ShouldExitCooldown() => combatHandler.CanAttack();
    protected override void BeginCooldown()
    {
        stayStationaryDuringCooldown = Random.value < phaseController.CurrentPhase.stationaryChance;
        if (stayStationaryDuringCooldown) combatMovement?.StopStrafe();
        base.BeginCooldown();
    }

    public override void HandleCooldown()
    {
        if (stayStationaryDuringCooldown || combatMovement == null) { motor.StopMovement(); return; }
        if (target == null || context.damageController.IsDamaged || motor.StopMove)
        {
            combatMovement.StopStrafe();
            return;
        }
        if (combatMovement.strafeCoroutine == null) combatMovement.StartStrafe(self, target);
    }
    protected override void FinishCooldown()
    {
        combatMovement?.StopStrafe();
        motor.StopMovement();
        base.FinishCooldown();
    }

    private void MoveToSpellRange()
    {
        var phase = phaseController.CurrentPhase;
        EnemyPhaseSpell nearest = null;
        float nearestGap = float.PositiveInfinity;
        if (phase != null && context.emitter != null && context.spellInventory != null)
        {
            foreach (var spell in phase.spells)
            {
                if (spell == null || spell.spell == null || spell.usageChance <= 0f) continue;
                float gap = distanceToTarget < spell.minCastDistance ? spell.minCastDistance - distanceToTarget :
                    spell.maxCastDistance > 0f ? Mathf.Max(0f, distanceToTarget - spell.maxCastDistance) : 0f;
                if (gap >= nearestGap) continue;
                nearest = spell;
                nearestGap = gap;
            }
        }
        if (nearest == null || nearestGap <= 0f) { motor.StopMovement(); return; }
        if (distanceToTarget > nearest.maxCastDistance && nearest.maxCastDistance > 0f)
            motor.MoveCharacter(target.position);
        else
        {
            Vector3 away = self.position - target.position;
            Vector3 direction = away.sqrMagnitude > 0f ? away.normalized : -self.forward;
            motor.MoveCharacter(self.position + direction * nearestGap);
        }
    }
}
