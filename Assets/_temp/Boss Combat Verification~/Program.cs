using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Random = UnityEngine.Random;

public class TestBrain : BossBrain { public void Tick() => Update(); }
public class ReturnToCombatState : AIState<EnemyStateContext>
{
    public override void Enter() { }
    public override void Exit() { }
    public override AIStateResult Run() => AIStateResult.Attack;
}
public class UnusedState : AIState<EnemyBrainContext>
{
    public override void Enter() { }
    public override void Exit() { }
    public override AIStateResult Run() => AIStateResult.None;
}
public class SpecialState : AIState<EnemyBrainContext>
{
    public int Runs;
    public override void Enter() { }
    public override void Exit() { }
    public override AIStateResult Run() { Runs++; return AIStateResult.None; }
}

public class Fixture
{
    public readonly BossPhaseController Controller = new BossPhaseController();
    public readonly TestBrain Brain = new TestBrain();
    public readonly BossCombatState State = new BossCombatState();
    public readonly FakeWeapon Weapon = new FakeWeapon();
    public readonly BossBrainContext Context;
    public readonly FakeCombat Combat;
    public readonly AttackSO First = Set();
    public readonly AttackSO Second = Set();
    public readonly List<BossPhaseState> Phases;

    public Fixture()
    {
        Time.time = 0f;
        Random.Choices.Clear();
        Random.Calls = 0;
        Phases = new List<BossPhaseState>
        {
            new BossPhaseState { attackSets = new List<AttackSO> { First, Second } },
            new BossPhaseState { maxActivationValue = 0.5f, attackSets = new List<AttackSO> { Set() } }
        };
        Field(typeof(BossPhaseController), Controller, "phases", Phases);
        Field(typeof(BossBrain), Brain, "phaseController", Controller);
        foreach (string field in new[] { "idle", "patrol", "chase" })
            Field(typeof(EnemyBrain), Brain, field, new ReturnToCombatState());
        Field(typeof(EnemyBrain), Brain, "attack", State);
        foreach (string field in new[] { "strafe", "wait", "moveToStart" })
            Field(typeof(EnemyBrain), Brain, field, new UnusedState());
        Lifecycle(typeof(BossPhaseController), Controller, "OnEnable");
        Lifecycle(typeof(BossBrain), Brain, "OnEnable");
        Context = (BossBrainContext)Brain.CreateContext();
        Context.weaponSetter.CurrentWeapon = Weapon;
        Combat = new FakeCombat(Context.weaponSetter);
        Context.Combat = Combat;
        Context.stats.Health.Depleted += () => Context.damageController.IsDead = true;
        Brain.Init(Context);
        Brain.SetActivated(true);
        Brain.Tick();
    }
    public static AttackSO Set() => new AttackSO
    {
        attackList = new List<WeaponAttack> { new WeaponAttack() },
        powerAttack = new WeaponAttack()
    };
    public void CompleteSeries()
    {
        Combat.EndAttack();
        State.StepCoroutines();
        Time.time += 2f;
        State.StepCoroutines();
    }
    private static void Field(Type type, object instance, string name, object value) =>
        type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    private static void Lifecycle(Type type, object instance, string name) =>
        type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, null);
}

public static class Program
{
    private static int passed;
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Test(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
    public static void Main()
    {
        Test("Phase set is applied before ordinary attack", () =>
        {
            var f = new Fixture();
            Random.Choices.Enqueue(1);
            f.Brain.Tick();
            Check(f.Weapon.AttackSet == f.Second, "Weapon did not receive selected phase set");
            Check(f.Combat.CurrentAttack == f.Second.attackList[0], "Combat used another attack");
        });
        Test("Selection is stable during a running series", () =>
        {
            var f = new Fixture();
            f.Brain.Tick();
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(Random.Calls == 1 && f.Weapon.Overrides == 1, "Attack set was rerolled during series");
        });
        Test("Next series selects again after cooldown", () =>
        {
            var f = new Fixture();
            f.Brain.Tick();
            f.CompleteSeries();
            Random.Choices.Enqueue(1);
            f.Brain.Tick();
            Check(Random.Calls == 2 && f.Weapon.AttackSet == f.Second && f.Combat.AttackStarts == 2, "Next series did not select new set");
        });
        Test("Approaching target keeps the selected set", () =>
        {
            var f = new Fixture();
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(3f, 0f, 0f);
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(Random.Calls == 1 && f.Combat.AttackStarts == 0, "Approach rerolled set or started out-of-range attack");
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(0.5f, 0f, 0f);
            f.Brain.Tick();
            Check(Random.Calls == 1 && f.Combat.AttackStarts == 1, "Approach lost selected set");
        });
        Test("New phase replaces set after interrupting combat", () =>
        {
            var f = new Fixture();
            f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(f.Combat.Cancellations == 1 && f.State.ActiveCoroutines == 0, "Phase transition did not stop attack and coroutines");
            Time.time += 2f;
            f.Brain.Tick();
            Check(f.Weapon.AttackSet == f.Phases[1].attackSets[0], "New phase used previous set");
        });
        Test("Special state takes over and combat can resume", () =>
        {
            var f = new Fixture();
            f.Brain.Tick();
            var special = new SpecialState();
            special.Init(f.Context);
            f.Brain.ForceChangeState(special);
            Check(!f.Combat.IsAttacking && f.Combat.Subscribers == 0 && f.State.ActiveCoroutines == 0, "Combat resources survived state replacement");
            f.Brain.Tick();
            Check(special.Runs == 1 && f.Combat.AttackStarts == 1, "Special and combat ran together");
            f.Brain.ForceChangeState(f.State);
            Time.time += 2f;
            Random.Choices.Enqueue(1);
            f.Brain.Tick();
            Check(f.Combat.AttackStarts == 2 && f.Weapon.AttackSet == f.Second, "Combat did not resume with a fresh selection");
        });
        Test("Empty phase does not fall back to weapon default", () =>
        {
            var f = new Fixture();
            f.Weapon.OverrideAttackSet(Fixture.Set());
            f.Phases[0].attackSets.Clear();
            f.Brain.Tick();
            Check(f.Combat.AttackStarts == 0 && Random.Calls == 0, "Empty phase performed ordinary attack");
        });
        Test("Missing and empty sets are ignored", () =>
        {
            var f = new Fixture();
            f.Phases[0].attackSets = new List<AttackSO> { null, new AttackSO(), new AttackSO { attackList = new List<WeaponAttack>() }, f.Second };
            f.Brain.Tick();
            Check(f.Weapon.AttackSet == f.Second && f.Combat.AttackStarts == 1, "Invalid entries prevented valid set selection");
        });
        Test("Weapon change receives a phase set", () =>
        {
            var f = new Fixture();
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(3f, 0f, 0f);
            f.Brain.Tick();
            var replacement = new FakeWeapon();
            f.Context.weaponSetter.CurrentWeapon = replacement;
            Random.Choices.Enqueue(1);
            f.Brain.Tick();
            Check(replacement.AttackSet == f.Second, "Replacement weapon used its default set");
        });
        Test("Power attack uses the same selected phase set", () =>
        {
            var f = new Fixture();
            f.Context.CombatHandler.UsePower = true;
            Random.Choices.Enqueue(1);
            f.Brain.Tick();
            Check(f.Combat.CurrentAttack == f.Second.powerAttack, "Power attack used a different set");
        });
        Test("Missing weapon leaves room for a special state", () =>
        {
            var f = new Fixture();
            f.Context.weaponSetter.CurrentWeapon = null;
            f.Brain.Tick();
            var special = new SpecialState();
            special.Init(f.Context);
            f.Brain.ForceChangeState(special);
            f.Brain.Tick();
            Check(f.Combat.AttackStarts == 0 && special.Runs == 1, "Missing weapon blocked special state");
        });
        Console.WriteLine("Passed: " + passed);
    }
}
