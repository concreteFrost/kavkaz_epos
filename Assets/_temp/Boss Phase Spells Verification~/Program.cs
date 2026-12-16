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

public class CountingSpecialMove : BaseAISpecialMove
{
    public int Starts;
    public int Runs;
    public int Exits;
    public int Cleanups;
    public bool CompleteOnRun;
    public Action DuringEnter;
    public Action DuringRun;
    public override void Enter()
    {
        base.Enter();
        Starts++;
        StartCoroutine(Waiting());
        DuringEnter?.Invoke();
    }
    private System.Collections.IEnumerator Waiting() { while (true) yield return null; }
    public override AIStateResult Run()
    {
        Runs++;
        DuringRun?.Invoke();
        return CompleteOnRun ? AIStateResult.Chase : base.Run();
    }
    public override void Exit() { Exits++; base.Exit(); }
    public override void OnFightEnded() => Cleanups++;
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
        Random.Values.Clear();
        Random.Calls = 0;
        Random.ValueCalls = 0;
        Phases = new List<BossPhaseState>
        {
            new BossPhaseState { spellUsageChance = 1f, attackSets = new List<AttackSO> { First, Second } },
            new BossPhaseState { spellUsageChance = 1f, maxActivationValue = 0.5f, attackSets = new List<AttackSO> { Set() } }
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
    public void Configure(params EnemySpecialAction[] actions)
    {
        Phases[0].specialActions = new List<EnemySpecialAction>(actions);
        Brain.Init(Context);
        Brain.SetActivated(true);
        Brain.Tick();
    }
    public void RestartAt(float distance)
    {
        ((FakeDamage)Context.fov.currentTarget).Origin.position = new Vector3(distance, 0f, 0f);
        Brain.Init(Context);
        Brain.SetActivated(true);
        Brain.Tick();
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
        Test("Phase spell overrides inventory selection and is added when missing", () =>
        {
            var f = new Fixture();
            var oldSpell = new SpellProjectileSO();
            var phaseSpell = new SpellProjectileSO();
            var inventory = Inventory(oldSpell);
            f.Context.spellInventory = inventory;
            f.Phases[0].spells.Add(phaseSpell);
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(inventory.CurrentItem.itemSO == phaseSpell && inventory.items.Count == 2, "Phase spell was not added and selected");
            Check(inventory.items[0].itemSO == oldSpell && ((FakeEmitter)f.Context.emitter).Starts == 1, "Original item changed or cast did not start");
        });
        Test("Phase magic works with an empty inventory", () =>
        {
            var f = new Fixture();
            var inventory = new CharacterSpellInventory();
            inventory.Init();
            f.Context.spellInventory = inventory;
            var spell = new SpellProjectileSO();
            f.Phases[0].spells.Add(spell);
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(inventory.items.Count == 1 && inventory.CurrentItem.itemSO == spell && ((FakeEmitter)f.Context.emitter).Starts == 1, "Empty inventory blocked phase magic");
        });
        Test("Phase spell selection skips nulls and stays stable during cast", () =>
        {
            var f = new Fixture();
            var inventory = new FakeSpellInventory();
            f.Context.spellInventory = inventory;
            var first = new SpellProjectileSO();
            var second = new SpellProjectileSO();
            f.Phases[0].spells.AddRange(new[] { null, first, null, second });
            f.RestartAt(0.5f);
            Random.Choices.Enqueue(1);
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(inventory.CurrentItem.itemSO == second && inventory.Selections == 1 && inventory.RandomSelections == 0, "Phase spell was rerolled or selected from inventory");
        });
        Test("Phase change selects the new phase spell without duplicating existing items", () =>
        {
            var f = new Fixture();
            var first = new SpellProjectileSO();
            var second = new SpellProjectileSO();
            var inventory = Inventory(first);
            inventory.items.Add(new SpellData { itemSO = second });
            f.Context.spellInventory = inventory;
            f.Phases[0].spells.Add(first);
            f.Phases[1].spells.Add(second);
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(inventory.CurrentItem.itemSO == first, "First phase spell missing");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Time.time += 2f;
            f.Brain.Tick();
            f.Brain.Tick();
            Check(inventory.CurrentItem.itemSO == second && inventory.items.Count == 2, "New phase retained old spell or duplicated an inventory item");
        });
        Test("Invalid phase list cannot select unrelated inventory spells", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Phases[0].spells.Add(null);
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 0 && f.Combat.AttackStarts == 1, "Invalid phase list used unrelated inventory magic");
        });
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
        Test("Special action waits for its own initial cooldown", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove();
            f.Configure(Action(move, 2f));
            Time.time = 1f;
            f.Brain.Tick();
            Check(move.Starts == 0, "Special action started before ready");
            Time.time = 2f;
            f.Brain.Tick();
            Check(move.Starts == 1 && f.Combat.Cancellations == 1, "Ready special did not interrupt ordinary combat");
        });
        Test("Ready action is selected instead of waiting for another cooldown", () =>
        {
            var f = new Fixture();
            var slow = new CountingSpecialMove();
            var fast = new CountingSpecialMove();
            f.Configure(Action(slow, 10f), Action(fast, 1f));
            Time.time = 1f;
            f.Brain.Tick();
            Check(fast.Starts == 1 && slow.Starts == 0, "Scheduler selected an unavailable action");
            for (int i = 0; i < 3; i++) f.Brain.Tick();
            Check(fast.Starts == 1 && slow.Starts == 0, "Another action replaced the running special");
        });
        Test("Nonrepeating action runs once per phase without changing settings", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove { CompleteOnRun = true };
            var action = Action(move, 1f, false);
            f.Configure(action);
            Time.time = 1f;
            f.Brain.Tick();
            Time.time = 10f;
            f.Brain.Tick();
            f.Brain.Tick();
            Check(move.Starts == 1, "Nonrepeating action repeated");
            Check(!action.wasExecuted && !action.isProcessing && action.currentCooldown == 0f, "Runtime state changed serialized settings");
        });
        Test("Repeat cooldown starts when action completes", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove();
            f.Configure(Action(move, 2f));
            Time.time = 2f;
            f.Brain.Tick();
            Time.time = 5f;
            move.isFinished = true;
            f.Brain.Tick();
            Time.time = 6f;
            f.Brain.Tick();
            Check(move.Starts == 1, "Repeat cooldown started at action start");
            Time.time = 7f;
            f.Brain.Tick();
            Check(move.Starts == 2, "Action did not repeat after its completion cooldown");
        });
        Test("Completing one action does not reset another timer", () =>
        {
            var f = new Fixture();
            var first = new CountingSpecialMove { CompleteOnRun = true };
            var second = new CountingSpecialMove();
            f.Configure(Action(first, 1f, false), Action(second, 3f));
            Time.time = 1f;
            f.Brain.Tick();
            Time.time = 3f;
            f.Brain.Tick();
            Check(first.Starts == 1 && second.Starts == 1, "Another action timer was reset");
        });
        Test("Shared action keeps cooldown across phases and can run once in each", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove { CompleteOnRun = true };
            f.Phases[1].specialActions.Add(Action(move, 10f, false));
            f.Configure(Action(move, 1f, false));
            Time.time = 1f;
            f.Brain.Tick();
            Time.time = 1.5f;
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(move.Starts == 1, "Phase change reset a pending cooldown");
            Time.time = 2f;
            f.Brain.Tick();
            Check(move.Starts == 2, "Shared action lost its preserved cooldown or phase allowance");
        });
        Test("Phase change cancels running special and its coroutines", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove();
            f.Configure(Action(move, 1f));
            Time.time = 1f;
            f.Brain.Tick();
            Check(move.ActiveCoroutines == 1, "Test special did not start work");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(move.Exits == 1 && move.ActiveCoroutines == 0, "Phase change left special work running");
            Check(f.Controller.CurrentPhase == f.Phases[1], "Phase change was blocked by special");
        });
        Test("Pause cancels special and allows retry after cooldown", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove();
            f.Configure(Action(move, 1f, false));
            Time.time = 1f;
            f.Brain.Tick();
            f.Brain.SetPaused(true);
            Check(move.Exits == 1 && move.ActiveCoroutines == 0, "Pause did not cancel special");
            Time.time = 5f;
            f.Brain.Tick();
            Check(move.Starts == 1, "Paused brain restarted special");
            f.Brain.SetPaused(false);
            f.Brain.Tick();
            Check(move.Starts == 2, "Canceled action was consumed as completed");
        });
        Test("Death cancels active action and cleans shared effects once", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove();
            f.Phases[1].specialActions.Add(Action(move, 1f));
            f.Configure(Action(move, 1f));
            Time.time = 1f;
            f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(100f, OperationType.Negative);
            f.Controller.EndFight();
            Check(move.Exits == 1 && move.ActiveCoroutines == 0 && move.Cleanups == 1, "Death cleanup duplicated or missed work");
            Check(!f.Brain.isActivated, "Dead boss brain remained active");
        });
        Test("Death inside special Run cannot restart chase", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove { CompleteOnRun = true };
            move.DuringRun = () => f.Context.stats.Health.ChangeCurrent(100f, OperationType.Negative);
            f.Configure(Action(move, 1f));
            Time.time = 1f;
            f.Brain.Tick();
            Check(!f.Brain.isActivated && f.Brain.currentState == null && move.Cleanups == 1, "Special return restarted stopped state machine");
        });
        Test("Death inside special Enter leaves no tracked action", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove();
            move.DuringEnter = () => f.Context.stats.Health.ChangeCurrent(100f, OperationType.Negative);
            f.Configure(Action(move, 1f));
            Time.time = 1f;
            f.Brain.Tick();
            Check(!f.Brain.isActivated && f.Brain.currentState == null && move.Exits == 1, "Special Enter survived death");
        });
        Test("External state replacement cancels instead of completing special", () =>
        {
            var f = new Fixture();
            var move = new CountingSpecialMove();
            f.Configure(Action(move, 1f, false));
            Time.time = 1f;
            f.Brain.Tick();
            f.Brain.ForceChangeState(f.State);
            Time.time = 2f;
            f.Brain.Tick();
            Check(move.Starts == 2 && move.Exits == 1, "External cancellation consumed nonrepeating action");
        });
        Test("Special spell uses inventory selection and cancellation stops delayed cast", () =>
        {
            var f = new Fixture();
            var inventory = (FakeSpellInventory)f.Context.spellInventory;
            var originalItem = inventory.CurrentItem;
            var originalSpell = originalItem.itemSO;
            var emitter = (FakeEmitter)f.Context.emitter;
            var move = new SpecialSpellCast { specialSpell = new SpellProjectileSO() };
            f.Configure(Action(move, 1f));
            Time.time = 1f;
            f.Brain.Tick();
            Check(inventory.CurrentItem.itemSO == move.specialSpell && originalItem.itemSO == originalSpell, "Spell cast mutated original inventory item");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            move.StepCoroutines();
            Check(move.ActiveCoroutines == 0 && emitter.Starts == 0 && inventory.CurrentItem == originalItem, "Canceled delayed spell still cast or lost selection");
        });
        Test("Special spell completes and restores previous selection", () =>
        {
            var f = new Fixture();
            var inventory = (FakeSpellInventory)f.Context.spellInventory;
            var originalItem = inventory.CurrentItem;
            var emitter = (FakeEmitter)f.Context.emitter;
            var move = new SpecialSpellCast { specialSpell = new SpellProjectileSO() };
            f.Configure(Action(move, 1f, false));
            Time.time = 1f;
            f.Brain.Tick();
            move.StepCoroutines();
            Check(emitter.Starts == 1 && emitter.IsEmitting, "Special spell did not start emitter");
            emitter.IsEmitting = false;
            move.StepCoroutines();
            f.Brain.Tick();
            Check(move.ActiveCoroutines == 0 && inventory.CurrentItem == originalItem, "Completed spell did not release state");
        });
        Test("Summon passes boss target and cleans spawned enemies on death", () =>
        {
            GameObject.Spawned.Clear();
            var f = new Fixture();
            var move = new SpecialSummonAction { summonPrefab = new GameObject(), summonPosition = new Transform() };
            f.Configure(Action(move, 1f, false));
            Time.time = 1f;
            f.Brain.Tick();
            Check(GameObject.Spawned.Count == 1 && GameObject.Spawned[0].Initializations == 1, "Summon did not initialize helper");
            Check(GameObject.Spawned[0].fovController.Target == f.Context.fov.currentTarget, "Summon did not inherit boss target");
            f.Context.stats.Health.ChangeCurrent(100f, OperationType.Negative);
            move.OnFightEnded();
            Check(GameObject.Spawned[0].lifecycle.Deaths == 1, "Summon cleanup duplicated or missed helper death");
        });
        Test("Ordinary magic runs in combat with no special actions", () =>
        {
            var f = new Fixture();
            var spell = new SpellProjectileSO();
            var inventory = Inventory(spell);
            f.Context.spellInventory = inventory;
            f.Context.CombatHandler.EmitRange = 8f;
            f.RestartAt(6f);
            f.Brain.Tick();
            Check(f.Phases[0].specialActions.Count == 0, "Test unexpectedly configured special actions");
            Check(((FakeEmitter)f.Context.emitter).Starts == 1 && inventory.CurrentItem.itemSO == spell, "Combat did not select and cast inventory spell");
            Check(f.Brain.currentState == f.State && f.Combat.AttackStarts == 0, "Magic replaced combat with a special state");
        });
        Test("Inventory availability matches random selection eligibility", () =>
        {
            var inventory = new CharacterSpellInventory();
            inventory.Init();
            inventory.items.Add(new SpellData { itemSO = new SpellProjectileSO(), quantity = 0 });
            inventory.items.Add(new SpellData { itemSO = new SpellProjectileSO(), usageChance = 0f });
            Check(!inventory.HasAvailableSpells && !inventory.TrySelectRandomSpell(), "Unavailable inventory items were selectable");
            var spell = new SpellProjectileSO();
            inventory.items.Add(new SpellData { itemSO = spell });
            Check(inventory.HasAvailableSpells && inventory.TrySelectRandomSpell() && inventory.CurrentItem.itemSO == spell, "Available inventory spell was missed");
        });
        Test("No magic falls back to melee without trying to cast", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = new CharacterSpellInventory();
            ((CharacterSpellInventory)f.Context.spellInventory).Init();
            f.RestartAt(6f);
            f.Brain.Tick();
            Check(f.Weapon.Overrides == 1 && ((FakeEmitter)f.Context.emitter).Starts == 0, "Empty magic inventory prevented melee selection");
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(0.5f, 0f, 0f);
            f.Brain.Tick();
            Check(f.Combat.AttackStarts == 1, "Boss did not approach and use melee");
        });
        Test("Boss without melee sets or weapon can cast at close range", () =>
        {
            var f = new Fixture();
            f.Phases[0].attackSets.Clear();
            f.Context.weaponSetter.CurrentWeapon = null;
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 1 && f.Combat.AttackStarts == 0, "Mage required melee sets or a weapon");
        });
        Test("Melee boss does not require emitter or spell inventory", () =>
        {
            var f = new Fixture();
            f.Context.emitter = null;
            f.Context.spellInventory = null;
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(f.Combat.AttackStarts == 1, "Missing magic components blocked melee");
        });
        Test("Spell selection is stable during cast and repeats after cooldown", () =>
        {
            var f = new Fixture();
            var inventory = new FakeSpellInventory { Available = true };
            var emitter = (FakeEmitter)f.Context.emitter;
            f.Context.spellInventory = inventory;
            f.Context.CombatHandler.EmitRange = 8f;
            f.RestartAt(6f);
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(inventory.RandomSelections == 1 && emitter.Starts == 1, "Spell was selected again during cast");
            emitter.IsEmitting = false;
            f.State.StepCoroutines();
            Time.time += 2f;
            f.State.StepCoroutines();
            f.Brain.Tick();
            Check(inventory.RandomSelections == 2 && emitter.Starts == 2, "Next spell did not follow combat cooldown");
        });
        Test("Phase transition cancels ordinary magic through combat Exit", () =>
        {
            var f = new Fixture();
            var emitter = (FakeEmitter)f.Context.emitter;
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Context.CombatHandler.EmitRange = 8f;
            f.RestartAt(6f);
            f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(!emitter.IsEmitting && emitter.Ends == 1 && f.State.ActiveCoroutines == 0, "Old phase left magic running");
        });
        Test("Spirit summon interrupts combat magic and remains a separate action", () =>
        {
            GameObject.Spawned.Clear();
            var f = new Fixture();
            var emitter = (FakeEmitter)f.Context.emitter;
            var summon = new SpecialSummonAction { summonPrefab = new GameObject(), summonPosition = new Transform() };
            f.Phases[0].specialActions.Add(Action(summon, 1f, false));
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Context.CombatHandler.EmitRange = 8f;
            f.RestartAt(6f);
            f.Brain.Tick();
            Check(emitter.IsEmitting, "Ordinary magic did not start");
            Time.time = 1f;
            f.Brain.Tick();
            Check(GameObject.Spawned.Count == 1 && !emitter.IsEmitting && f.State.ActiveCoroutines == 0, "Summon ran alongside ordinary cast");
            Time.time = 3f;
            f.Brain.Tick();
            f.Brain.Tick();
            Check(emitter.Starts == 2, "Combat magic did not resume after spirit summon");
        });
        Test("New phases default to twenty percent spell chance", () =>
        {
            Check(new BossPhaseState().spellUsageChance == 0.2f, "Unexpected default spell chance");
        });
        Test("Zero chance disables spells even without melee sets", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Phases[0].attackSets.Clear();
            f.Phases[0].spellUsageChance = 0f;
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 0 && Random.ValueCalls == 0, "Disabled spell chance still allowed casting");
        });
        Test("Full chance casts at close range without probability roll", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Phases[0].spellUsageChance = 1f;
            Random.Values.Enqueue(1f);
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 1 && Random.ValueCalls == 0, "Full chance was affected by distance or random boundary");
        });
        Test("Failed chance picks melee even at a distance and holds decision", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Context.CombatHandler.EmitRange = 8f;
            f.Phases[0].spellUsageChance = 0.2f;
            Random.Values.Enqueue(0.7f);
            f.RestartAt(6f);
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 0 && Random.ValueCalls == 1, "Distance forced casting or approach rerolled probability");
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(0.5f, 0f, 0f);
            f.Brain.Tick();
            Check(f.Combat.AttackStarts == 1 && Random.ValueCalls == 1, "Melee choice was not kept during approach");
        });
        Test("Successful chance casts once without rolling each frame", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Context.CombatHandler.EmitRange = 8f;
            f.Phases[0].spellUsageChance = 0.2f;
            Random.Values.Enqueue(0.1f);
            f.RestartAt(6f);
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 1 && Random.ValueCalls == 1, "Successful cast was rerolled");
        });
        Test("Next combat action rolls phase probability again", () =>
        {
            var f = new Fixture();
            var emitter = (FakeEmitter)f.Context.emitter;
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Context.CombatHandler.EmitRange = 8f;
            f.Phases[0].spellUsageChance = 0.2f;
            Random.Values.Enqueue(0.1f);
            f.RestartAt(6f);
            f.Brain.Tick();
            Random.Values.Enqueue(0.9f);
            emitter.IsEmitting = false;
            f.State.StepCoroutines();
            Time.time += 2f;
            f.State.StepCoroutines();
            f.Brain.Tick();
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(0.5f, 0f, 0f);
            f.Brain.Tick();
            Check(emitter.Starts == 1 && f.Combat.AttackStarts == 1 && Random.ValueCalls == 2, "Next action did not switch to rolled melee choice");
        });
        Test("Phase transition uses the new phase spell chance", () =>
        {
            var f = new Fixture();
            var emitter = (FakeEmitter)f.Context.emitter;
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Context.CombatHandler.EmitRange = 8f;
            f.Phases[0].spellUsageChance = 0f;
            f.Phases[1].spellUsageChance = 1f;
            f.RestartAt(6f);
            f.Brain.Tick();
            Check(emitter.Starts == 0, "First phase ignored zero chance");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            f.Brain.Tick();
            Check(emitter.Starts == 1, "Second phase did not apply its spell chance");
        });
        Test("Ordinary mixed enemies retain existing distance policy", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Context.CombatHandler.EmitRange = 8f;
            f.Phases[0].spellUsageChance = 0f;
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(6f, 0f, 0f);
            var ordinary = new BaseEnemyMixedCombatState<EnemyBrainContext>();
            ordinary.Init(f.Context);
            ordinary.Enter();
            ordinary.Run();
            Check(((FakeEmitter)f.Context.emitter).Starts == 1, "Boss probability altered ordinary enemy policy");
        });
        Test("Mage without melee can use available magic at positive chance", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = Inventory(new SpellProjectileSO());
            f.Phases[0].attackSets.Clear();
            f.Phases[0].spellUsageChance = 0.2f;
            Random.Values.Enqueue(0.9f);
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 1, "Mage was blocked by unavailable melee alternative");
        });
        Console.WriteLine("Passed: " + passed);
    }

    private static EnemySpecialAction Action(BaseAISpecialMove move, float cooldown, bool repeat = true) =>
        new EnemySpecialAction { specialMove = move, minCooldown = cooldown, maxCooldown = cooldown, canRepeat = repeat };

    private static CharacterSpellInventory Inventory(SpellProjectileSO spell)
    {
        var inventory = new CharacterSpellInventory();
        inventory.Init();
        inventory.items.Add(new SpellData { itemSO = spell, quantity = 5 });
        return inventory;
    }
}
