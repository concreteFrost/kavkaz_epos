using System;
using System.Collections.Generic;
using System.Reflection;

public class TestState<T> : AIState<T>
{
    public int Entries;
    public int Exits;
    public override void Enter() => Entries++;
    public override void Exit() => Exits++;
    public override AIStateResult Run() => AIStateResult.None;
}

public class TestBossBrain : BossBrain
{
    public void Tick() => Update();
}

public class Fixture
{
    public readonly BossPhaseController Controller = new BossPhaseController();
    public readonly TestBossBrain Brain = new TestBossBrain();
    public readonly TestState<EnemyStateContext> Idle = new TestState<EnemyStateContext>();
    public readonly TestState<EnemyStateContext> Chase = new TestState<EnemyStateContext>();
    public readonly List<BossPhaseState> Phases = new List<BossPhaseState>
    {
        new BossPhaseState { debugName = "First", maxActivationValue = 1f },
        new BossPhaseState { debugName = "Second", maxActivationValue = 0.7f },
        new BossPhaseState { debugName = "Third", maxActivationValue = 0.3f }
    };
    public readonly BossBrainContext Context;
    public HealthModel Health => Context.stats.Health;

    public Fixture()
    {
        Set(typeof(BossPhaseController), Controller, "phases", Phases);
        Set(typeof(BossBrain), Brain, "phaseController", Controller);
        Set(typeof(EnemyBrain), Brain, "idle", Idle);
        Set(typeof(EnemyBrain), Brain, "patrol", new TestState<EnemyStateContext>());
        Set(typeof(EnemyBrain), Brain, "chase", Chase);
        foreach (string field in new[] { "attack", "strafe", "wait", "moveToStart" })
            Set(typeof(EnemyBrain), Brain, field, new TestState<EnemyBrainContext>());

        Lifecycle(typeof(BossPhaseController), Controller, "OnEnable");
        Lifecycle(typeof(BossBrain), Brain, "OnEnable");
        Context = (BossBrainContext)Brain.CreateContext();
        Health.Depleted += () => Context.damageController.IsDead = true;
        Brain.Init(Context);
        Brain.SetActivated(true);
    }

    public void Damage(float amount) => Health.ChangeCurrent(amount, OperationType.Negative);
    public static void Lifecycle(Type type, object instance, string method) =>
        type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, null);
    private static void Set(Type type, object instance, string field, object value) =>
        type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
}

public static class Program
{
    private static int passed;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Test(string name, Action test)
    {
        test();
        passed++;
        Console.WriteLine("PASS " + name);
    }

    public static void Main()
    {
        Test("Initial phase and context connection", () =>
        {
            var f = new Fixture();
            Check(f.Controller.CurrentPhase == f.Phases[0], "First phase was not activated");
            Check(f.Context.phaseController == f.Controller, "Controller was not passed to context");
        });

        Test("Deferred transition exits the state and preserves target", () =>
        {
            var f = new Fixture();
            object target = f.Context.fov.currentTarget;
            f.Damage(30f);
            Check(f.Controller.CurrentPhase == f.Phases[0] && f.Idle.Exits == 0, "Health callback changed AI state");
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1], "Threshold did not activate next phase");
            Check(f.Idle.Exits == 1 && f.Idle.CoroutineStops == 1, "State was not force-exited once");
            Check(f.Chase.Entries == 1 && f.Context.fov.currentTarget == target, "Target or chase state was lost");
        });

        Test("Large damage keeps sequential phase order", () =>
        {
            var f = new Fixture();
            f.Damage(80f);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1], "Second phase was skipped");
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[2], "Third phase was not requested after second");
        });

        Test("Healing does not roll phase back", () =>
        {
            var f = new Fixture();
            f.Damage(30f);
            f.Brain.Tick();
            f.Health.ResetCurrent();
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1] && f.Chase.Entries == 1, "Healing restarted or reverted phase");
        });

        Test("Death overrides queued phase transition", () =>
        {
            var f = new Fixture();
            f.Damage(40f);
            f.Damage(60f);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[0], "Dead boss entered next phase");
        });

        Test("Paused brain defers transition until resumed", () =>
        {
            var f = new Fixture();
            f.Brain.SetPaused(true);
            f.Damage(30f);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[0], "Paused brain applied phase");
            f.Brain.SetPaused(false);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1], "Resume lost pending phase");
        });

        Test("Airborne boss applies transition after landing", () =>
        {
            var f = new Fixture();
            f.Context.motor.IsJumping = true;
            f.Damage(30f);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[0], "Airborne state was interrupted");
            f.Context.motor.IsJumping = false;
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1], "Landing lost pending phase");
        });

        Test("Controller disable and enable restore health subscription", () =>
        {
            var f = new Fixture();
            f.Controller.isActiveAndEnabled = false;
            Fixture.Lifecycle(typeof(BossPhaseController), f.Controller, "OnDisable");
            f.Damage(40f);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[0], "Disabled controller requested phase");
            f.Controller.isActiveAndEnabled = true;
            Fixture.Lifecycle(typeof(BossPhaseController), f.Controller, "OnEnable");
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1], "Enable did not reconsider health");
        });

        Test("Brain enable restores phase request subscription", () =>
        {
            var f = new Fixture();
            f.Brain.isActiveAndEnabled = false;
            Fixture.Lifecycle(typeof(BossBrain), f.Brain, "OnDisable");
            f.Damage(40f);
            f.Brain.isActiveAndEnabled = true;
            Fixture.Lifecycle(typeof(BossBrain), f.Brain, "OnEnable");
            f.Brain.SetActivated(true);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1], "Brain enable lost health threshold");
        });

        Test("Reinitialization replaces health subscription", () =>
        {
            var f = new Fixture();
            var newHealth = new HealthModel(100f);
            f.Controller.Init(newHealth);
            var field = typeof(LevelStatModel).GetField("CurrentChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(field.GetValue(f.Health) == null, "Old health retained subscription");
            f.Controller.Init(newHealth);
            var handlers = (Delegate)field.GetValue(newHealth);
            Check(handlers.GetInvocationList().Length == 1, "Reinitialization duplicated subscription");
            Check(f.Controller.CurrentPhase == f.Phases[0], "New attempt did not reset first phase");
        });

        Test("Maximum health changes re-evaluate phase percentage", () =>
        {
            var f = new Fixture();
            f.Health.ChangeMax("test", 100f, OperationType.Positive);
            f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1], "Maximum health change was ignored");
        });

        Test("Final phase does not request another transition", () =>
        {
            var f = new Fixture();
            f.Damage(80f);
            f.Brain.Tick();
            f.Brain.Tick();
            int requests = 0;
            f.Controller.PhaseChangeRequested += () => requests++;
            f.Damage(1f);
            f.Brain.Tick();
            Check(requests == 0 && f.Controller.CurrentPhase == f.Phases[2], "Final phase requested another transition");
        });

        Console.WriteLine("Passed: " + passed);
    }
}
