using System;
using UnityEngine;
using Random = UnityEngine.Random;

public static class SpellChanceTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static BossPhaseSpell Entry(float chance) => new BossPhaseSpell
    {
        spell = new SpellProjectileSO(), usageChance = chance
    };

    private static CharacterSpellInventory Inventory()
    {
        var inventory = new CharacterSpellInventory();
        inventory.Init();
        return inventory;
    }

    private static void Start(Fixture f, float roll, float distance = 0.5f)
    {
        Random.Values.Enqueue(roll);
        f.RestartAt(distance);
        f.Brain.Tick();
    }

    public static void Run(Action<string, Action> test)
    {
        test("Each spell has its own probability interval", () =>
        {
            foreach (float roll in new[] { 0.1f, 0.25f, 0.7f })
            {
                var f = new Fixture();
                var first = Entry(0.2f);
                var second = Entry(0.1f);
                f.Phases[0].spells.AddRange(new[] { first, second });
                var inventory = Inventory();
                f.Context.spellInventory = inventory;
                Start(f, roll);
                if (roll < 0.3f)
                    Check(inventory.CurrentItem.itemSO == (roll < 0.2f ? first.spell : second.spell), "Wrong spell probability interval");
                else
                    Check(f.Combat.AttackStarts == 1 && ((FakeEmitter)f.Context.emitter).Starts == 0, "Remaining probability did not select melee");
                Check(Random.ValueCalls == 1, "Choice rolled more than once");
            }
        });
        test("Missing spell is added without changing another inventory item", () =>
        {
            var f = new Fixture();
            var inventory = Inventory();
            var old = new SpellData { itemSO = new SpellProjectileSO() };
            inventory.items.Add(old);
            f.Context.spellInventory = inventory;
            var entry = Entry(1f);
            f.Phases[0].spells.Add(entry);
            Start(f, 0.4f);
            Check(inventory.items.Count == 2 && inventory.items[0] == old && inventory.CurrentItem.itemSO == entry.spell, "Missing phase spell was not added safely");
        });
        test("Existing phase spell is reused without duplication", () =>
        {
            var f = new Fixture();
            var entry = Entry(1f);
            var item = new SpellData { itemSO = entry.spell, quantity = 0 };
            var inventory = Inventory();
            inventory.items.Add(item);
            f.Context.spellInventory = inventory;
            f.Phases[0].spells.Add(entry);
            Start(f, 0.5f);
            Check(inventory.items.Count == 1 && inventory.CurrentItem == item && item.quantity == 1, "Existing spell was duplicated or not replenished");
        });
        test("Zero and invalid entries cannot cast or consume probability", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.AddRange(new[] { null, new BossPhaseSpell(), Entry(0f) });
            Start(f, 0f);
            Check(((FakeEmitter)f.Context.emitter).Starts == 0 && f.Combat.AttackStarts == 1 && Random.ValueCalls == 0, "Disabled entries remained selectable");
        });
        test("Empty phase does not cast unrelated inventory magic", () =>
        {
            var f = new Fixture();
            f.Context.spellInventory = new FakeSpellInventory { Available = true };
            Start(f, 0f);
            Check(((FakeEmitter)f.Context.emitter).Starts == 0 && f.Combat.AttackStarts == 1, "Empty phase used the inventory fallback");
        });
        test("Sum above one is normalized and full chance includes upper boundary", () =>
        {
            var f = new Fixture();
            var first = Entry(1f);
            var second = Entry(1f);
            f.Phases[0].spells.AddRange(new[] { first, second });
            var inventory = Inventory();
            f.Context.spellInventory = inventory;
            Start(f, 1f);
            Check(inventory.CurrentItem.itemSO == second.spell && ((FakeEmitter)f.Context.emitter).Starts == 1, "Normalized probabilities lost the last interval");
        });
        test("Approach holds a failed magic choice without rolling every frame", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(0.2f));
            Start(f, 0.8f, 6f);
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(Random.ValueCalls == 1 && ((FakeEmitter)f.Context.emitter).Starts == 0, "Approach rerolled spell probability");
        });
        test("Cast keeps selected spell and next action rolls again", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(0.2f));
            Start(f, 0.1f);
            var inventory = (FakeSpellInventory)f.Context.spellInventory;
            var emitter = (FakeEmitter)f.Context.emitter;
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(inventory.Selections == 1 && Random.ValueCalls == 1, "Running cast changed spell");
            Random.Values.Enqueue(0.8f);
            emitter.IsEmitting = false;
            f.State.StepCoroutines();
            Time.time += 2f;
            f.State.StepCoroutines();
            f.Brain.Tick();
            Check(Random.ValueCalls == 2 && emitter.Starts == 1 && f.Combat.AttackStarts == 1, "Next action did not use a new probability roll");
        });
        test("Phase transition cancels old cast and selects new phase magic", () =>
        {
            var f = new Fixture();
            var first = Entry(1f);
            var second = Entry(1f);
            f.Phases[0].spells.Add(first);
            f.Phases[1].spells.Add(second);
            Start(f, 0.5f);
            var emitter = (FakeEmitter)f.Context.emitter;
            f.Context.stats.Health.ChangeCurrent(60f, OperationType.Negative);
            f.Brain.Tick();
            Check(!emitter.IsEmitting && f.State.ActiveCoroutines == 0, "Phase change left the old cast running");
            Time.time += 2f;
            f.Brain.Tick();
            f.Brain.Tick();
            Check(f.Context.spellInventory.CurrentItem.itemSO == second.spell && emitter.Starts == 2, "New phase used old spell settings");
        });
        test("Caster without melee still casts a positive chance spell", () =>
        {
            var f = new Fixture();
            f.Phases[0].attackSets.Clear();
            f.Context.weaponSetter.CurrentWeapon = null;
            f.Phases[0].spells.Add(Entry(0.1f));
            Start(f, 0.9f);
            Check(((FakeEmitter)f.Context.emitter).Starts == 1, "Caster was blocked by missing melee attacks");
        });
        test("Zero chance cannot cast even without melee", () =>
        {
            var f = new Fixture();
            f.Phases[0].attackSets.Clear();
            f.Phases[0].spells.Add(Entry(0f));
            Start(f, 0f);
            Check(((FakeEmitter)f.Context.emitter).Starts == 0 && Random.ValueCalls == 0, "Zero chance mage cast a spell");
        });
        test("Ordinary enemies retain inventory spell selection", () =>
        {
            var f = new Fixture();
            var inventory = new FakeSpellInventory { Available = true };
            f.Context.spellInventory = inventory;
            f.Context.CombatHandler.EmitRange = 8f;
            ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(6f, 0f, 0f);
            var ordinary = new BaseEnemyMixedCombatState<EnemyBrainContext>();
            ordinary.Init(f.Context);
            ordinary.Enter();
            ordinary.Run();
            Check(inventory.RandomSelections == 1 && ((FakeEmitter)f.Context.emitter).Starts == 1, "Boss phase chances changed ordinary enemy selection");
        });
    }
}
