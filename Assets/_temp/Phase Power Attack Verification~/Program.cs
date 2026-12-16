using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class Fixture
{
    public readonly EnemyPhaseController Controller = new EnemyPhaseController();
    public readonly CharacterStatsController Stats = new CharacterStatsController();
    public readonly CharacterBehaviourStatsSO Behaviour = new CharacterBehaviourStatsSO();
    public readonly EnemyPhaseProfileSO First = new EnemyPhaseProfileSO();
    public readonly EnemyPhaseProfileSO Second = new EnemyPhaseProfileSO { powerAttackChance = 0.8f };
    public readonly EnemyCombatHandler Handler;

    public Fixture()
    {
        Random.Values.Clear();
        Controller.Configuration.phases.Add(new EnemyPhaseEntry { profile = First });
        Controller.Configuration.phases.Add(new EnemyPhaseEntry { profile = Second, maxActivationValue = 0.5f });
        var aggression = new AggressionHandler(0.65f);
        Controller.Init(Stats.Health, aggression, new CharacterLifecycle());
        Handler = new EnemyCombatHandler(Behaviour, Stats, aggression, Controller);
    }
    public void NextPhase()
    {
        Stats.Health.ChangeCurrent(60f, OperationType.Negative);
        Controller.ActivateNextPhase();
    }
}

public static class Program
{
    private static int passed;
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.00001f;
    private static void Test(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
    public static void Main()
    {
        Test("Default phase supplies 35 percent to actual combat handler", () =>
        {
            var f = new Fixture(); Check(Near(f.Handler.GetPowerAttackChance(), 0.35f), "Handler ignored phase default");
            Random.Values.Enqueue(0.3f); Check(f.Handler.WillPowerAttack(), "Roll below phase chance failed");
            Random.Values.Enqueue(0.4f); Check(!f.Handler.WillPowerAttack(), "Roll above phase chance succeeded");
        });
        Test("Taking damage raises runtime chance without changing profile", () =>
        {
            var f = new Fixture(); f.Handler.RegisterDamage();
            Check(Near(f.Handler.GetPowerAttackChance(), 0.4f) && Near(f.First.powerAttackChance, 0.35f), "Damage mutated profile or lost bonus");
            f.Handler.ResetPowerAttackChance(); Check(Near(f.Handler.GetPowerAttackChance(), 0.35f), "Reset did not return phase baseline");
        });
        Test("Switching phase updates chance without recreating handler", () =>
        {
            var f = new Fixture(); f.NextPhase();
            Check(Near(f.Handler.GetPowerAttackChance(), 0.8f), "Handler retained first phase chance");
            f.Handler.RegisterDamage(); Check(Near(f.Handler.GetPowerAttackChance(), 0.85f), "New phase lost adaptive chance");
            f.Handler.ResetPowerAttackChance(); Check(Near(f.Handler.GetPowerAttackChance(), 0.8f), "Reset used previous phase baseline");
        });
        Test("Damage bonus stays separate when phase baseline changes", () =>
        {
            var f = new Fixture(); f.Handler.RegisterDamage(); f.NextPhase();
            Check(Near(f.Handler.GetPowerAttackChance(), 0.85f), "Old baseline stacked with new phase");
        });
        Test("Characters sharing a phase profile keep separate bonuses", () =>
        {
            var first = new Fixture(); var second = new Fixture();
            second.Controller.Configuration.phases[0].profile = first.First;
            first.Handler.RegisterDamage();
            Check(Near(first.Handler.GetPowerAttackChance(), 0.4f) && Near(second.Handler.GetPowerAttackChance(), 0.35f), "Damage bonus leaked to another character");
        });
        Test("Accumulated chance is capped and resettable", () =>
        {
            var f = new Fixture(); for (int i = 0; i < 30; i++) f.Handler.RegisterDamage();
            Check(Near(f.Handler.GetPowerAttackChance(), 1f), "Chance exceeded 100 percent");
            f.Handler.ResetPowerAttackChance(); Check(Near(f.Handler.GetPowerAttackChance(), 0.35f), "Bonus did not reset");
        });
        Console.WriteLine($"RESULT {passed} tests passed");
    }
}
