using System;
using UnityEngine;
using Random = UnityEngine.Random;

public static class SpellDistanceTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static BossPhaseSpell Entry(float min, float max, float chance = 1f) =>
        new BossPhaseSpell { spell = new SpellProjectileSO(), minCastDistance = min, maxCastDistance = max, usageChance = chance };

    private static void Position(Fixture f, float distance) =>
        ((FakeDamage)f.Context.fov.currentTarget).Origin.position = new Vector3(distance, 0f, 0f);

    public static void Run(Action<string, Action> test)
    {
        test("Spell range includes boundaries and zero maximum is unlimited", () =>
        {
            var entry = Entry(3f, 8f);
            Check(!entry.IsInRange(2.9f) && entry.IsInRange(3f) && entry.IsInRange(8f) && !entry.IsInRange(8.1f), "Wrong range boundaries");
            entry.maxCastDistance = 0f;
            Check(entry.IsInRange(100f) && !entry.IsInRange(2f), "Unlimited maximum lost minimum distance");
        });
        test("Close target excludes ranged spell before probability roll", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(3f, 8f));
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(Random.ValueCalls == 0 && f.Combat.AttackStarts == 1 && ((FakeEmitter)f.Context.emitter).Starts == 0, "Close target selected ranged magic");
        });
        test("Maximum distance excludes spell without forcing a cast", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(0f, 4f));
            f.RestartAt(6f);
            f.Brain.Tick();
            Check(Random.ValueCalls == 0 && ((FakeEmitter)f.Context.emitter).Starts == 0 && f.Weapon.Overrides == 1, "Out of range spell was selected");
        });
        test("Configured spell range replaces ordinary enemy emit range for boss", () =>
        {
            var f = new Fixture();
            f.Context.CombatHandler.EmitRange = 2f;
            f.Phases[0].spells.Add(Entry(3f, 8f));
            f.RestartAt(6f);
            f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 1, "General emit range overrode boss spell settings");
        });
        test("Ineligible spell does not increase the chance of remaining spell", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(3f, 8f, 0.7f));
            f.Phases[0].spells.Add(Entry(0f, 2f, 0.2f));
            Random.Values.Enqueue(0.4f);
            f.RestartAt(0.5f);
            f.Brain.Tick();
            Check(Random.ValueCalls == 1 && ((FakeEmitter)f.Context.emitter).Starts == 0 && f.Combat.AttackStarts == 1, "Unavailable probability was transferred to another spell");
        });
        test("Target entering minimum range before cast triggers melee without another chance roll", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(3f, 8f));
            f.RestartAt(6f);
            Position(f, 0.5f);
            f.Brain.Tick();
            Check(Random.ValueCalls == 1 && ((FakeEmitter)f.Context.emitter).Starts == 0 && f.Combat.AttackStarts == 1, "Range change started invalid cast or rerolled magic");
        });
        test("Running cast is not canceled when target moves close", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(3f, 8f));
            f.RestartAt(6f);
            f.Brain.Tick();
            Position(f, 0.5f);
            f.Brain.Tick();
            var emitter = (FakeEmitter)f.Context.emitter;
            Check(emitter.Starts == 1 && emitter.Ends == 0 && emitter.IsEmitting && Random.ValueCalls == 1, "Distance check changed running magic");
        });
        test("Next action reads live distance when cast finishes between brain updates", () =>
        {
            var f = new Fixture();
            f.Phases[0].spells.Add(Entry(3f, 8f));
            f.RestartAt(6f);
            f.Brain.Tick();
            Position(f, 0.5f);
            var emitter = (FakeEmitter)f.Context.emitter;
            emitter.IsEmitting = false;
            f.State.StepCoroutines();
            Time.time += 2f;
            f.State.StepCoroutines();
            f.Brain.Tick();
            Check(emitter.Starts == 1 && f.Combat.AttackStarts == 1 && Random.ValueCalls == 1, "Next action used stale ranged distance");
        });
        test("Mage fallback also respects spell minimum distance", () =>
        {
            var f = new Fixture();
            f.Phases[0].attackSets.Clear();
            f.Phases[0].spells.Add(Entry(3f, 8f));
            f.RestartAt(0.5f);
            for (int i = 0; i < 5; i++) f.Brain.Tick();
            Check(((FakeEmitter)f.Context.emitter).Starts == 0 && Random.ValueCalls == 0, "Mage fallback bypassed spell range");
        });
    }
}
