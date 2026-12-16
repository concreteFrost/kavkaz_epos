using System;

public static class PhaseAggressionTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static bool Near(float actual, float expected) => Math.Abs(actual - expected) < 0.0001f;

    public static void Run(Action<string, Action> test)
    {
        test("Default phase preserves base aggression", () =>
        {
            var f = new Fixture();
            Check(new BossPhaseState().aggressionMultiplier == 1f, "Unexpected default multiplier");
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, 0.65f), "Default phase changed combat tempo");
        });
        test("Initial phase applies multiplier through existing tempo calculation", () =>
        {
            var f = new Fixture();
            var handler = f.Context.stateTracker.aggressionHandler;
            var originalTempo = handler.GetCombatTempo();
            f.Phases[0].aggressionMultiplier = 1.5f;
            f.RestartAt(0.5f);
            var phaseTempo = handler.GetCombatTempo();
            Check(Near(handler.Aggression, 0.975f), "Initial phase multiplier not applied");
            Check(phaseTempo.attackCooldown < originalTempo.attackCooldown &&
                phaseTempo.strafeChance < originalTempo.strafeChance &&
                phaseTempo.strafeDuration < originalTempo.strafeDuration, "Aggression did not speed up existing combat tempo");
        });
        test("Later phase multiplies original aggression without stacking", () =>
        {
            var f = new Fixture();
            f.Phases[0].aggressionMultiplier = 0.5f;
            f.Phases[1].aggressionMultiplier = 1.25f;
            f.RestartAt(0.5f);
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, 0.325f), "First phase value incorrect");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, 0.8125f), "Phase multiplier stacked on previous phase");
        });
        test("Existing handler clamps increased aggression to one", () =>
        {
            var f = new Fixture();
            f.Phases[0].aggressionMultiplier = 3f;
            f.RestartAt(0.5f);
            var handler = f.Context.stateTracker.aggressionHandler;
            Check(handler.Aggression == 1f && handler.GetCombatTempo().strafeChance == 0f, "High multiplier escaped normalized aggression range");
            f.Phases[0].aggressionMultiplier = 0f;
            f.RestartAt(0.5f);
            Check(handler.Aggression == 0f, "Zero multiplier did not lower aggression");
        });
        test("Shared behaviour stats remain unchanged and bosses stay independent", () =>
        {
            var first = new Fixture();
            var second = new Fixture();
            var shared = new CharacterBehaviourStatsSO { aggression = 0.4f };
            first.Context.stateTracker.aggressionHandler = new AggressionHandler(shared);
            second.Context.stateTracker.aggressionHandler = new AggressionHandler(shared);
            first.Phases[0].aggressionMultiplier = 2f;
            second.Phases[0].aggressionMultiplier = 0.5f;
            first.RestartAt(0.5f);
            second.RestartAt(0.5f);
            Check(Near(first.Context.stateTracker.aggressionHandler.Aggression, 0.8f) &&
                Near(second.Context.stateTracker.aggressionHandler.Aggression, 0.2f) && Near(shared.aggression, 0.4f), "Phase mutated shared stats or another boss");
        });
        test("Death removes the phase override and restores behaviour stats", () =>
        {
            var f = new Fixture();
            f.Phases[0].aggressionMultiplier = 1.5f;
            f.RestartAt(0.5f);
            f.Context.stats.Health.ChangeCurrent(100f, OperationType.Negative);
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, f.Context.stateTracker.stats.aggression), "Phase aggression survived fight end");
        });
        test("Reinitializing a fight does not retain the previous phase boost", () =>
        {
            var f = new Fixture();
            f.Phases[1].aggressionMultiplier = 1.5f;
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, 0.975f), "Second phase did not activate");
            f.Brain.Init(f.Context);
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, 0.65f), "New fight inherited old multiplier");
        });
        test("Phase observers see aggression already applied", () =>
        {
            var f = new Fixture();
            f.Phases[1].aggressionMultiplier = 1.4f;
            float observed = -1f;
            f.Controller.PhaseChanged += phase => observed = f.Context.stateTracker.aggressionHandler.Aggression;
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(Near(observed, 0.91f), "Phase event fired before combat tempo changed");
        });
    }
}
