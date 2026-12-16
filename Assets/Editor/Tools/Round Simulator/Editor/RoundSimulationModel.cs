using System;
using System.Collections.Generic;

namespace KavkazEpos.EditorTools.RoundSimulation
{
    internal enum RoundItemKind { Item, Money, Experience }

    internal sealed class RoundItem
    {
        public string Name;
        public RoundItemKind Kind;
    }

    internal sealed class RoundDrop
    {
        public int ItemIndex;
        public int Minimum;
        public int Maximum;
        public double Chance;
    }

    internal sealed class RoundLootSource
    {
        public string Name;
        public bool IsEnemy;
        public bool IsBoss;
        public int Experience;
        public RoundEnemyCombat Combat;
        public readonly List<RoundDrop> Drops = new List<RoundDrop>();
    }

    internal sealed class RoundLocationData
    {
        public string Name;
        public int Bonfires;
        public readonly List<RoundItem> Items = new List<RoundItem>();
        public readonly List<RoundLootSource> Sources = new List<RoundLootSource>();
        public readonly List<string> Warnings = new List<string>();
    }

    internal readonly struct RoundPlayerCombat
    {
        public readonly double Health;
        public readonly double DamagePerSecond;

        public RoundPlayerCombat(double health, double damagePerSecond)
        {
            Health = health;
            DamagePerSecond = damagePerSecond;
        }
    }

    internal sealed class RoundSimulationSettings
    {
        public const int DefaultRuns = 2000;
        public int Runs = DefaultRuns;
        public int Seed = 0;
        public int StartLevel = 1;
        public long StartExperience;
        public long StartMoney;
        public double PlayerHealth;
        public double PlayerDamagePerSecond;
        public Func<int, RoundPlayerCombat> PlayerStatsAtLevel;
        public int MaximumAttemptsPerEnemy = 10;
        public int BaseLevelCost;
        public int QuadraticLevelCost;
        public int LinearLevelCost;

        public RoundPlayerCombat PlayerCombatAt(int level)
        {
            if (level < 1) throw new ArgumentException("Уровень героя должен быть положительным.");
            var combat = PlayerStatsAtLevel != null ? PlayerStatsAtLevel(level) :
                new RoundPlayerCombat(PlayerHealth, PlayerDamagePerSecond);
            if (combat.Health <= 0 || double.IsNaN(combat.Health) || double.IsInfinity(combat.Health) ||
                combat.DamagePerSecond <= 0 || double.IsNaN(combat.DamagePerSecond) || double.IsInfinity(combat.DamagePerSecond))
                throw new ArgumentException("По данным персонажа не удалось определить здоровье и урон в секунду.");
            return combat;
        }
    }

    internal sealed class RoundDistribution
    {
        public double Mean;
        public long Low;
        public long Median;
        public long High;
        public double ZeroChance;

        public static RoundDistribution From(long[] samples)
        {
            if (samples.Length == 0) throw new ArgumentException("Нет результатов расчёта.");
            double sum = 0;
            int zeroes = 0;
            foreach (long sample in samples)
            {
                sum += sample;
                if (sample == 0) zeroes++;
            }
            Array.Sort(samples);
            return new RoundDistribution
            {
                Mean = sum / samples.Length,
                Low = Percentile(samples, 0.1),
                Median = Percentile(samples, 0.5),
                High = Percentile(samples, 0.9),
                ZeroChance = (double)zeroes / samples.Length
            };
        }

        private static long Percentile(long[] samples, double percentile)
        {
            int index = Math.Max(0, (int)Math.Ceiling(percentile * samples.Length) - 1);
            return samples[index];
        }
    }

    internal sealed class RoundSimulationResult
    {
        public RoundDistribution MoneyFound;
        public RoundDistribution MoneyLeft;
        public RoundDistribution Experience;
        public RoundDistribution Level;
        public RoundDistribution RemainingExperience;
        public RoundDistribution[] Items;
        public int Runs;
        public RoundDistribution Deaths;
        public double CompletionChance;
        public double[] EnemyDeathMeans;
        public double[] EnemyFailureChances;
    }
}
