using System;

/// <summary>Общий для мозгов людей и животных порядок переходов фаз и исполнения специальных состояний.</summary>
public sealed class EnemyPhaseRunner
{
    private readonly EnemyStateContext context;
    private readonly EnemyPhaseController controller;
    private readonly AIStateMachine states;
    private readonly Func<IAIState> normalState;
    private readonly Action<IAIState> changeState;
    private readonly Action stop;
    private bool phaseChangeRequested;
    private EnemyPhaseController.ActionRuntime currentAction;

    public EnemyPhaseRunner(EnemyStateContext context, AIStateMachine states, Func<IAIState> normalState, Action<IAIState> changeState, Action stop)
    {
        this.context = context;
        controller = context.stateTracker.phaseController;
        this.states = states;
        this.normalState = normalState;
        this.changeState = changeState;
        this.stop = stop;
    }

    public void Enable()
    {
        controller.PhaseChangeRequested -= RequestPhaseChange;
        controller.FightEnded -= OnFightEnded;
        controller.PhaseChangeRequested += RequestPhaseChange;
        controller.FightEnded += OnFightEnded;
        controller.CheckNextPhase();
    }
    public void Disable()
    {
        controller.PhaseChangeRequested -= RequestPhaseChange;
        controller.FightEnded -= OnFightEnded;
        Cancel();
    }
    private void RequestPhaseChange() => phaseChangeRequested = true;
    private void OnFightEnded() { Cancel(); stop(); }

    public void BeforeTick()
    {
        if (phaseChangeRequested && controller.isActiveAndEnabled)
        {
            phaseChangeRequested = false;
            states.ForceExit();
            Finish(false);
            controller.ActivateNextPhase();
            changeState(normalState());
        }
        if (phaseChangeRequested || currentAction != null) return;
        if (states.CurrentState is EnemyCombatState combatState && combatState.IsCombatActionInProgress) return;
        var target = context.fov.currentTarget;
        if (target == null || target.IsDead || (context.DodgeMovement != null && context.DodgeMovement.IsDodging)) return;
        if (!controller.TrySelectSpecialAction(out var action)) return;
        states.ForceExit();
        action.specialMove.Init(context);
        currentAction = action;
        changeState(action.specialMove);
    }

    public void AfterTick()
    {
        if (currentAction == null) return;
        if (!ReferenceEquals(states.CurrentState, currentAction.specialMove)) { Finish(true); return; }
        if (!currentAction.specialMove.isFinished) return;
        Finish(true);
        changeState(normalState());
    }

    public void StateChanged()
    {
        if (currentAction != null && !ReferenceEquals(states.CurrentState, currentAction.specialMove)) Finish(false);
    }
    public void Cancel() { phaseChangeRequested = false; Finish(false); }
    private void Finish(bool completed)
    {
        if (currentAction == null) return;
        var action = currentAction;
        currentAction = null;
        controller.FinishSpecialAction(action, completed);
    }
}
