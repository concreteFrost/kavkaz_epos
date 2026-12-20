using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Random = UnityEngine.Random;

public class TestBrain : EnemyBrain { public void Tick() => Update(); }
public class TestAnimalBrain : AnimalEnemyBrain { public void Tick() => RunStates(); }
public class TestStrafeState : BaseStrafeState<EnemyBrainContext> { }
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
public class UnusedAnimalState : AIState<AnimalEnemyBrainContext>
{
    public override void Enter() { }
    public override void Exit() { }
    public override AIStateResult Run() => AIStateResult.None;
}
public class CountingSpecialMove : BaseAISpecialMove
{
    public int Starts;
    public int Exits;
    public int Cleanups;
    public bool Complete;
    public override void Enter() { base.Enter(); Starts++; }
    public override AIStateResult Run() => Complete ? AIStateResult.Chase : AIStateResult.None;
    public override void Exit() { Exits++; base.Exit(); }
    public override void OnFightEnded() => Cleanups++;
}

public class Fixture
{
    public readonly EnemyPhaseController Controller = new EnemyPhaseController();
    public readonly TestBrain Brain = new TestBrain();
    public readonly EnemyCombatState State = new EnemyCombatState();
    public readonly FakeWeapon Weapon = new FakeWeapon();
    public readonly CharacterLifecycle Lifecycle = new CharacterLifecycle();
    public readonly EnemyBrainContext Context = new EnemyBrainContext();
    public readonly FakeCombat Combat;
    public readonly AttackSO First = Set();
    public readonly AttackSO Second = Set();
    public List<EnemyPhaseEntry> Phases => Controller.Configuration.phases;

    public Fixture(bool natural = false)
    {
        Time.time = 0f;
        Random.Choices.Clear(); Random.Values.Clear(); Random.Calls = 0; Random.ValueCalls = 0;
        Controller.Configuration.phases = new List<EnemyPhaseEntry>
        {
            new EnemyPhaseEntry { profile = new EnemyPhaseProfileSO { aggression = 0.65f } },
            new EnemyPhaseEntry { profile = new EnemyPhaseProfileSO { aggression = 0.9f }, maxActivationValue = 0.5f }
        };
        Context.stateTracker.phaseController = Controller;
        Weapon.BaseSet = Set();
        Context.weaponSetter.CurrentWeapon = Weapon;
        Combat = natural ? new FakeCombat { BaseSet = Set() } : new FakeCombat(Context.weaponSetter);
        Context.Combat = Combat;
        Context.stats.Health.Depleted += () => Context.damageController.IsDead = true;
        foreach (string name in new[] { "idle", "patrol", "chase" }) Field(typeof(EnemyBrain), Brain, name, new ReturnToCombatState());
        Field(typeof(EnemyBrain), Brain, "attack", State);
        foreach (string name in new[] { "strafe", "wait", "moveToStart" }) Field(typeof(EnemyBrain), Brain, name, new UnusedState());
        Restart();
    }
    public static AttackSO Set() => new AttackSO { attackList = new List<WeaponAttack> { new WeaponAttack() }, powerAttack = new WeaponAttack() };
    public static void Field(Type type, object instance, string name, object value) => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    public void Restart(float distance = 0.5f)
    {
        Brain.ForceStop();
        ((FakeDamage)Context.fov.currentTarget).Origin.position = new Vector3(distance, 0f, 0f);
        Controller.Init(Context.stats.Health, Context.stateTracker.aggressionHandler, Lifecycle);
        Brain.Init(Context); Brain.SetActivated(true); Brain.Tick();
    }
    public EnemyPhaseSpell Spell(float chance = 1f, float min = 0f, float max = 0f)
    {
        var result = new EnemyPhaseSpell { spell = new SpellProjectileSO(), usageChance = chance, minCastDistance = min, maxCastDistance = max };
        Phases[0].profile.spells.Add(result); return result;
    }
    public CountingSpecialMove Special(bool repeat = true, float cooldown = 0f)
    {
        var action = new EnemyPhaseSpecialAction { canRepeat = repeat, minCooldown = cooldown, maxCooldown = cooldown };
        var move = new CountingSpecialMove();
        Phases[0].specialActions.Add(action);
        action.specialMove = move;
        Restart(); return move;
    }
    public void CompleteSeries()
    {
        Combat.EndAttack(); State.StepCoroutines(); Time.time += 2f; State.StepCoroutines();
    }
}

public sealed class ChaseReviewContext : BaseAIContext, IChaseStateContext
{
    UnityEngine.Transform IChaseStateContext.self => self;
    public FakeMotor MotorInstance = new FakeMotor();
    public FakeFov FovInstance = new FakeFov();
    public IAIMovement Motor => MotorInstance;
    public IEnemyPerception fov => FovInstance;
    public IDamagable damageController => null;
    public EnemyChaseHandler ChaseHandler { get; } = new EnemyChaseHandler(new CharacterBehaviourStatsSO());
}
public sealed class ChaseReviewState : BaseChaseState<ChaseReviewContext> { }
public static class Program
{
    private static int passed;
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static bool Near(float value, float expected) => Math.Abs(value - expected) < 0.0001f;
    private static void Test(string name, Action test) { test(); passed++; Console.WriteLine("PASS " + name); }
    public static void Main()
    {
        Test("Empty overrides retain weapon attacks", () =>
        {
            var f = new Fixture(); f.Brain.Tick();
            Check(f.Combat.CurrentAttack == f.Weapon.BaseSet.attackList[0], "Base weapon attack lost");
        });
        Test("Natural attacks work without inventory or emitter", () =>
        {
            var f = new Fixture(true); f.Context.emitter = null; f.Context.spellInventory = null; f.Restart(); f.Brain.Tick();
            Check(f.Combat.CurrentAttack == f.Combat.BaseSet.attackList[0], "Natural attack unavailable");
        });
        Test("Phase override selected before attack and stable during series", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.overrideAttackSets.AddRange(new[] { f.First, f.Second }); f.Restart();
            Random.Choices.Enqueue(1); f.Brain.Tick();
            int calls = Random.Calls;
            for (int i = 0; i < 4; i++) f.Brain.Tick();
            Check(f.Weapon.AttackSet == f.Second && f.Combat.CurrentAttack == f.Second.attackList[0], "Wrong override");
            Check(Random.Calls == calls, "Override rerolled during attack");
        });
        Test("Next action selects again after cooldown", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.overrideAttackSets.AddRange(new[] { f.First, f.Second }); f.Restart(); f.Brain.Tick(); f.CompleteSeries();
            Random.Choices.Enqueue(1); f.Brain.Tick();
            Check(f.Combat.CurrentAttack == f.Second.attackList[0], "Next action reused old override");
        });
        Test("Empty next phase cancels attack and clears override", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.overrideAttackSets.Add(f.First); f.Restart(); f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[1].profile, "Phase did not advance");
            Check(f.Weapon.AttackSet == f.Weapon.BaseSet && !f.Combat.IsAttacking && f.Combat.Subscribers == 0, "Old attack leaked");
        });
        Test("Combat exit restores natural set too", () =>
        {
            var f = new Fixture(true); f.Phases[0].profile.overrideAttackSets.Add(f.First); f.Restart(); f.Brain.Tick(); f.Brain.ForceStop();
            Check(f.Combat.AttackSet == f.Combat.BaseSet && f.State.ActiveCoroutines == 0, "Natural override leaked");
        });
        Test("Weapon replacement clears old weapon override", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.overrideAttackSets.Add(f.First); f.Restart(); f.Brain.Tick();
            f.Context.weaponSetter.CurrentWeapon = new FakeWeapon { BaseSet = Fixture.Set() }; f.Brain.ForceStop();
            Check(f.Weapon.AttackSet == f.Weapon.BaseSet, "Unequipped weapon retained phase set");
        });
        Test("Aggression is absolute and profile data remains unchanged", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.aggression = 0.2f; f.Phases[1].profile.aggression = 0.8f; f.Restart();
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, 0.2f), "Initial aggression wrong");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick();
            Check(Near(f.Context.stateTracker.aggressionHandler.Aggression, 0.8f), "Phase aggression stacked");
            Check(Near(f.Phases[0].profile.aggression, 0.2f) && Near(f.Phases[1].profile.aggression, 0.8f), "Profile mutated");
        });
        Test("Characters sharing profile have independent phase progress", () =>
        {
            var f = new Fixture(); var other = new EnemyPhaseController(); other.Configuration.phases.Add(new EnemyPhaseEntry { profile = f.Phases[0].profile });
            var health = new HealthModel(100f); var aggression = new AggressionHandler(0.65f);
            other.Init(health, aggression, new CharacterLifecycle());
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick();
            Check(other.CurrentPhase == f.Phases[0].profile && f.Controller.CurrentPhase == f.Phases[1].profile, "Shared phase progress");
        });
        Test("Spell selection preserves melee remainder and rolls once", () =>
        {
            var phase = new EnemyPhaseProfileSO(); var entry = new EnemyPhaseSpell { spell = new SpellProjectileSO(), usageChance = 0.25f };
            phase.spells.Add(entry); Random.Values.Clear(); Random.Values.Enqueue(0.2f); Random.ValueCalls = 0;
            Check(EnemyPhaseSpellSelector.Select(phase, 4f, true) == entry && Random.ValueCalls == 1, "Extra spell roll");
            Random.Values.Enqueue(0.3f); Check(EnemyPhaseSpellSelector.Select(phase, 4f, true) == null, "Melee remainder lost");
        });
        Test("Spell selector filters distance and zero chances", () =>
        {
            var f = new Fixture(); f.Spell(0f); var entry = f.Spell(1f, 3f, 5f);
            Check(EnemyPhaseSpellSelector.Select(f.Phases[0].profile, 2f, true) == null, "Too-close spell allowed");
            Check(EnemyPhaseSpellSelector.Select(f.Phases[0].profile, 6f, true) == null, "Too-far spell allowed");
            Check(EnemyPhaseSpellSelector.Select(f.Phases[0].profile, 3f, true) == entry, "Boundary excluded");
        });
        Test("Spell weights above one normalize", () =>
        {
            var phase = new EnemyPhaseProfileSO(); var a = new EnemyPhaseSpell { spell = new SpellProjectileSO(), usageChance = 0.8f };
            var b = new EnemyPhaseSpell { spell = new SpellProjectileSO(), usageChance = 0.4f }; phase.spells.Add(a); phase.spells.Add(b);
            Random.Values.Clear(); Random.Values.Enqueue(0.5f); Check(EnemyPhaseSpellSelector.Select(phase, 4f, true) == a, "First weight wrong");
            Random.Values.Enqueue(0.9f); Check(EnemyPhaseSpellSelector.Select(phase, 4f, true) == b, "Second weight wrong");
        });
        Test("Wait selector uses available phase spells without melee roll", () =>
        {
            var f = new Fixture(); var entry = f.Spell(0.05f, 3f, 6f); Random.Values.Enqueue(0.99f);
            Check(EnemyPhaseSpellSelector.Select(f.Phases[0].profile, 4f, false) == entry, "Wait state applied melee chance");
        });
        Test("Combat selects configured spell without inventory random chance", () =>
        {
            var f = new Fixture(); var entry = f.Spell(1f, 3f, 8f); f.Restart(4f); f.Brain.Tick();
            var inventory = (FakeSpellInventory)f.Context.spellInventory;
            Check(inventory.Selected.itemSO == entry.spell && inventory.RandomSelections == 0, "Inventory rerolled spell");
            Check(((FakeEmitter)f.Context.emitter).Starts == 1, "Spell not cast");
        });
        Test("Selected spell out of range before cast falls back to melee", () =>
        {
            var f = new Fixture(); f.Spell(1f, 3f, 8f); f.Restart(4f);
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(0.5f, 0f, 0f); f.Brain.Tick();
            Check(f.Combat.AttackStarts == 1 && ((FakeEmitter)f.Context.emitter).Starts == 0, "Out of range spell cast");
        });
        Test("Range change does not cancel running spell", () =>
        {
            var f = new Fixture(); f.Spell(1f, 3f, 8f); f.Restart(4f); f.Brain.Tick();
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(0.5f, 0f, 0f); f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).IsEmitting, "Running spell canceled");
        });
        Test("Caster without melee approaches spell range", () =>
        {
            var f = new Fixture(); f.Weapon.BaseSet = null; f.Spell(1f, 2f, 5f); f.Restart(7f); f.Brain.Tick();
            Check(f.Context.motor.Moves == 1 && Near(f.Context.motor.Destination.x, 7f), "Caster stayed outside range");
        });
        Test("Caster without melee retreats from minimum range", () =>
        {
            var f = new Fixture(); f.Weapon.BaseSet = null; f.Spell(1f, 3f, 5f); f.Restart(1f); f.Brain.Tick();
            Check(f.Context.motor.Moves == 1 && f.Context.motor.Destination.x < 0f, "Caster did not retreat");
        });
        Test("Inventory adds absent spell once and reuses existing entry", () =>
        {
            var inventory = new CharacterSpellInventory(); inventory.Init(); var spell = new SpellProjectileSO();
            inventory.SelectSpell(spell); var entry = inventory.CurrentItem; inventory.SelectSpell(spell);
            Check(inventory.items.Count == 1 && inventory.CurrentItem == entry, "Spell duplicated");
        });
        Test("Inventory random selection ignores unavailable quantities", () =>
        {
            var inventory = new CharacterSpellInventory(); inventory.Init();
            inventory.items.Add(new SpellData { itemSO = new SpellProjectileSO(), quantity = 0 });
            Check(!inventory.HasAvailableSpells && !inventory.TrySelectRandomSpell(), "Empty spell selected");
            var available = new SpellData { itemSO = new SpellProjectileSO(), quantity = 2 }; inventory.items.Add(available);
            Check(inventory.TrySelectRandomSpell() && inventory.CurrentItem == available, "Available spell ignored");
        });
        Test("Special action waits for melee completion and executes during cooldown", () =>
        {
            var f = new Fixture(); var move = f.Special(true, 2f); f.Brain.Tick(); Check(f.Combat.IsAttacking, "Melee not running");
            Time.time = 3f; f.Brain.Tick();
            Check(move.Starts == 0 && f.Combat.IsAttacking && f.Combat.Cancellations == 0, "Special interrupted melee");
            f.Combat.EndAttack(); f.Brain.Tick();
            Check(move.Starts == 0, "Special started before combat coroutine finished");
            f.State.StepCoroutines(); f.Brain.Tick();
            Check(move.Starts == 1 && f.Combat.Subscribers == 0, "Special did not start after melee");
        });
        Test("Special action waits for power attack completion", () =>
        {
            var f = new Fixture(); var move = f.Special(true, 2f); f.Context.CombatHandler.UsePower = true; f.Brain.Tick();
            Time.time = 3f; f.Brain.Tick();
            Check(move.Starts == 0 && f.Combat.IsAttacking, "Special interrupted power attack");
            f.Combat.EndAttack(); f.State.StepCoroutines(); f.Brain.Tick();
            Check(move.Starts == 1, "Special did not start after power attack");
        });
        Test("Special action waits for spell completion", () =>
        {
            var f = new Fixture(); f.Spell(); var move = f.Special(true, 2f); f.Brain.Tick();
            Time.time = 3f; f.Brain.Tick();
            Check(move.Starts == 0 && f.Context.emitter.IsEmitting, "Special interrupted spell");
            f.Context.emitter.EndEmit(); f.State.StepCoroutines(); f.Brain.Tick();
            Check(move.Starts == 1, "Special did not start after spell");
        });
        Test("Nonrepeating action runs once in phase", () =>
        {
            var f = new Fixture(); var move = f.Special(false); move.Complete = true;
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(move.Starts == 1, "One-shot special repeated");
        });
        Test("Special cooldown begins after completion", () =>
        {
            var f = new Fixture(); var move = f.Special(true, 2f); Time.time = 3f; f.Brain.Tick(); move.Complete = true; f.Brain.Tick();
            Time.time = 4f; f.Brain.Tick(); Check(move.Starts == 1, "Special ignored cooldown");
            Time.time = 5.1f; f.Brain.Tick(); Check(move.Starts == 2, "Special did not become ready");
        });
        Test("Phase transition cancels special action", () =>
        {
            var f = new Fixture(); var move = f.Special(); f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick();
            Check(move.Exits == 1 && move.isFinished && f.Controller.CurrentPhase == f.Phases[1].profile, "Special survived phase switch");
        });
        Test("Death clears combat and special runtime", () =>
        {
            var f = new Fixture(); var move = f.Special(); f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(100f, OperationType.Negative);
            Check(move.Cleanups == 1 && move.Exits == 1 && !f.Brain.isActivated, "Death cleanup incomplete");
            Check(!f.Controller.TrySelectSpecialAction(out _), "Dead controller offered ability");
        });
        Test("Lifecycle death without health event also ends phases", () =>
        {
            var f = new Fixture(); var move = f.Special(); f.Brain.Tick(); f.Lifecycle.NotifyAlive(false);
            Check(move.Cleanups == 1 && !f.Brain.isActivated && !f.Controller.TrySelectSpecialAction(out _), "Loaded death did not stop phases");
        });
        Test("Respawn resets phase and ability usage then resubscribes health", () =>
        {
            var f = new Fixture(); var move = f.Special(false); move.Complete = true; f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick();
            f.Context.stats.Health.ChangeCurrent(40f, OperationType.Negative);
            f.Context.damageController.IsDead = false; f.Context.stats.Health.ResetCurrent(); f.Brain.SetInitialState(); f.Lifecycle.NotifyAlive(true);
            Check(f.Controller.CurrentPhase == f.Phases[0].profile, "Respawn retained later phase");
            f.Brain.SetActivated(true); f.Brain.Tick(); Check(move.Starts == 2, "Ability usage not reset");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick(); Check(f.Controller.CurrentPhase == f.Phases[1].profile, "Respawn lost health subscription");
        });
        Test("Reinitialization leaves exactly one lifecycle subscription", () =>
        {
            var f = new Fixture(); f.Restart(); f.Restart();
            Check(f.Lifecycle.AliveStateChanged.GetInvocationList().Length == 1, "Lifecycle handler leaked");
        });
        Test("Low health initialization catches up phases before attacking", () =>
        {
            var f = new Fixture(); f.Phases.Add(new EnemyPhaseEntry { maxActivationValue = 0.2f, profile = new EnemyPhaseProfileSO { aggression = 1f } });
            f.Context.stats.Health.ChangeCurrent(90f, OperationType.Negative); f.Restart(); f.Brain.Tick();
            Check(f.Controller.CurrentPhase == f.Phases[2].profile && f.Combat.AttackStarts == 0, "Intermediate phase attacked on load");
        });
        Test("Animals complete nonrepeating specials without marking cancellation", () =>
        {
            var f = new Fixture(true); f.Brain.ForceStop();
            var context = new AnimalEnemyBrainContext { Combat = f.Combat, stateTracker = f.Context.stateTracker, stats = f.Context.stats };
            var brain = new TestAnimalBrain();
            foreach (string name in new[] { "idle", "patrol", "chase" }) Fixture.Field(typeof(AnimalEnemyBrain), brain, name, new ReturnToCombatState());
            Fixture.Field(typeof(AnimalEnemyBrain), brain, "attack", new EnemyCombatState());
            foreach (string name in new[] { "waitForTarget", "runaway", "strafe" }) Fixture.Field(typeof(AnimalEnemyBrain), brain, name, new UnusedAnimalState());
            var settings = new EnemyPhaseSpecialAction { canRepeat = false }; var move = new CountingSpecialMove { Complete = true };
            f.Phases[0].specialActions.Add(settings); settings.specialMove = move;
            f.Controller.Init(context.stats.Health, context.stateTracker.aggressionHandler, f.Lifecycle);
            brain.Init(context, context.damageController); brain.SetActivated(true);
            for (int i = 0; i < 5; i++) brain.Tick();
            Check(move.Starts == 1, "Animal special repeated after normal return");
        });
        Test("Stationary pause holds position without rerolling every frame", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.stationaryChance = 1f;
            var movement = new FakeStrafeMovement(); f.Context.combatMovement = movement;
            f.Context.stateTracker.strafeHandler = new EnemyStrafeHandler(new CharacterBehaviourStatsSO(), f.Context.stateTracker.aggressionHandler);
            var state = new TestStrafeState(); state.Init(f.Context);
            int calls = Random.ValueCalls; state.Enter();
            for (int i = 0; i < 10; i++) Check(state.Run() == AIStateResult.None, "Pause ended too early");
            Check(movement.Starts == 0 && Random.ValueCalls == calls + 1, "Stationary pause moved or rerolled");
            state.Exit(); Check(!movement.Enabled, "Pause left strafe enabled");
        });
        Test("Zero stationary chance keeps ordinary strafe", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.stationaryChance = 0f;
            var movement = new FakeStrafeMovement(); f.Context.combatMovement = movement;
            f.Context.stateTracker.strafeHandler = new EnemyStrafeHandler(new CharacterBehaviourStatsSO(), f.Context.stateTracker.aggressionHandler);
            var state = new TestStrafeState(); state.Init(f.Context); state.Enter();
            for (int i = 0; i < 4; i++) state.Run();
            Check(movement.Starts == 1, "Strafe did not start or restarted each frame");
            state.Exit(); Check(movement.strafeCoroutine == null, "Strafe leaked on exit");
        });
        Test("Stationary pause ends on timeout, target distance, loss and damage", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.stationaryChance = 1f;
            f.Context.combatMovement = new FakeStrafeMovement();
            var handler = new EnemyStrafeHandler(new CharacterBehaviourStatsSO(), f.Context.stateTracker.aggressionHandler);
            f.Context.stateTracker.strafeHandler = handler;
            var state = new TestStrafeState(); state.Init(f.Context); state.Enter();
            handler.OnDamageTaken(null); Check(state.Run() == AIStateResult.Chase, "Damage did not interrupt pause"); state.Exit();
            state.Enter(); ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(11f, 0f, 0f);
            Check(state.Run() == AIStateResult.Chase, "Pause ignored distant target"); state.Exit();
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(0.5f, 0f, 0f);
            state.Enter(); var oldDelta = Time.deltaTime; Time.deltaTime = 10f;
            Check(state.Run() == AIStateResult.Chase, "Pause did not time out"); Time.deltaTime = oldDelta; state.Exit();
            state.Enter(); ((FakeFov)f.Context.fov).currentTarget = null;
            Check(state.Run() == AIStateResult.Idle, "Pause ignored lost target"); state.Exit();
        });
        Test("New pause uses the current phase stationary chance", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.stationaryChance = 1f; f.Phases[1].profile.stationaryChance = 0f;
            var movement = new FakeStrafeMovement(); f.Context.combatMovement = movement;
            f.Context.stateTracker.strafeHandler = new EnemyStrafeHandler(new CharacterBehaviourStatsSO(), f.Context.stateTracker.aggressionHandler);
            var state = new TestStrafeState(); state.Init(f.Context); state.Enter(); state.Run(); state.Exit();
            Check(movement.Starts == 0, "First phase did not stand still");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick();
            state.Enter(); state.Run(); Check(movement.Starts == 1, "New phase kept previous pause choice"); state.Exit();
        });
        Test("Stationary attack cooldown does not retreat or reroll", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.stationaryChance = 1f;
            var movement = new FakeStrafeMovement(); f.Context.combatMovement = movement; f.Restart(); f.Brain.Tick();
            f.Combat.EndAttack(); f.State.StepCoroutines(); int calls = Random.ValueCalls;
            for (int i = 0; i < 5; i++) f.State.StepCoroutines();
            Check(movement.Moves == 0 && movement.Starts == 0 && Random.ValueCalls == calls, "Cooldown moved or rerolled");
            Time.time += 2f; f.State.StepCoroutines(); f.Brain.Tick();
            Check(f.Combat.AttackStarts == 2, "Stationary cooldown prevented next attack");
        });
        Test("Moving cooldown starts ordinary strafe once and stops at completion", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.stationaryChance = 0f;
            var movement = new FakeStrafeMovement(); f.Context.combatMovement = movement; f.Restart(); f.Brain.Tick();
            f.Combat.EndAttack(); f.State.StepCoroutines(); f.State.StepCoroutines();
            for (int i = 0; i < 5; i++) f.State.StepCoroutines();
            Check(movement.Starts == 1 && movement.Moves == 0, "Cooldown rerolled strafe or forced backward movement");
            Time.time += 2f; f.State.StepCoroutines();
            Check(movement.strafeCoroutine == null, "Cooldown left strafe running");
        });
        Test("Reentering active cooldown chooses stationary mode too", () =>
        {
            var f = new Fixture(); f.Phases[0].profile.stationaryChance = 1f;
            var movement = new FakeStrafeMovement(); f.Context.combatMovement = movement; f.Restart();
            f.Context.CombatHandler.StartAttackCooldown(); f.Brain.Tick(); f.State.StepCoroutines();
            Check(movement.Moves == 0 && f.Combat.AttackStarts == 0, "Reentered cooldown moved or attacked");
        });
        Test("Entries sharing one profile select their own direct special moves", () =>
        {
            var f = new Fixture(); var first = new CountingSpecialMove(); var second = new CountingSpecialMove();
            f.Phases[1].profile = f.Phases[0].profile;
            f.Phases[0].specialActions.Add(new EnemyPhaseSpecialAction { specialMove = first, canRepeat = false });
            f.Phases[1].specialActions.Add(new EnemyPhaseSpecialAction { specialMove = second, canRepeat = false });
            f.Restart(); f.Brain.Tick();
            Check(first.Starts == 1 && second.Starts == 0, "First entry selected another entry's action");
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative); f.Brain.Tick();
            Check(first.Exits == 1 && second.Starts == 1 && f.Controller.CurrentEntry == f.Phases[1], "Phase entry did not switch its action");
            Check(f.Controller.CurrentPhase == f.Phases[0].profile, "Shared profile was replaced");
        });
        Test("One phase entry supports several independent special actions", () =>
        {
            var f = new Fixture(); var first = new CountingSpecialMove { Complete = true }; var second = new CountingSpecialMove { Complete = true };
            f.Phases[0].specialActions.Add(new EnemyPhaseSpecialAction { specialMove = first, canRepeat = false });
            f.Phases[0].specialActions.Add(new EnemyPhaseSpecialAction { specialMove = second, canRepeat = false });
            f.Restart(); for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(first.Starts == 1 && second.Starts == 1, "Multiple direct actions did not each execute once");
        });
        Test("Shared profiles do not share character special action bindings", () =>
        {
            var f = new Fixture(); var other = new EnemyPhaseController(); var move = new CountingSpecialMove();
            other.Configuration.phases.Add(new EnemyPhaseEntry { profile = f.Phases[0].profile, specialActions = new List<EnemyPhaseSpecialAction> { new EnemyPhaseSpecialAction { specialMove = move } } });
            other.Init(new HealthModel(100f), new AggressionHandler(0.65f), new CharacterLifecycle());
            Check(other.TrySelectSpecialAction(out var selected) && selected.specialMove == move, "Other character lost its action");
            Check(!f.Controller.TrySelectSpecialAction(out _), "Special action leaked through shared profile");
        });
        Test("Entry without special actions keeps ordinary combat", () =>
        {
            var f = new Fixture(); f.Brain.Tick();
            Check(f.Combat.AttackStarts == 1 && !f.Controller.TrySelectSpecialAction(out _), "Entry requires a special action");
        });
        Test("Rejected spell cast releases combat state instead of freezing", () =>
        {
            var f = new Fixture(); f.Spell(1f, 0f, 8f);
            var emitter = (FakeEmitter)f.Context.emitter; emitter.RefuseCast = true;
            f.Restart(4f); f.Brain.Tick(); f.State.StepCoroutines();
            Time.time += 2f; f.State.StepCoroutines(); f.Brain.Tick();
            Check(emitter.Starts == 2, "Rejected spell left a completed coroutine blocking combat forever");
        });
        Test("Chase refreshes a moved target without advancing time", () =>
        {
            var context = new ChaseReviewContext(); var state = new ChaseReviewState(); state.Init(context); state.Enter();
            context.FovInstance.currentTarget.GetOrigin().position = new Vector3(8f,0f,0f);
            state.Run();
            context.FovInstance.currentTarget.GetOrigin().position = new Vector3(8f,0f,4f);
            state.Run();
            Check(context.MotorInstance.PathRequests==2 && Near(context.MotorInstance.Destination.z,4f),"Path still waits for timer");
            context.MotorInstance.PathReachable=false;
            Check(state.Run()==AIStateResult.Wait,"Unreachable target did not switch to wait");
            context.FovInstance.currentTarget=null;
            Check(state.Run()==AIStateResult.Idle,"Missing target did not switch to idle");
        });
        Console.WriteLine($"RESULT {passed} tests passed");
    }
}
