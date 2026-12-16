using System;

namespace KavkazEpos.EditorTools.RoundSimulation
{
    // Расчёт работает с отдельным снимком данных и не вызывает игровые компоненты.
    internal static class RoundSimulationEngine
    {
        private const long MaximumWork = 20000000;
        private const int MaximumRuns = 100000;

        public static RoundSimulationResult Run(RoundLocationData location,
            RoundSimulationSettings settings, Func<int, bool> cancel = null)
        {
            Validate(location, settings);
            var random = new Random(settings.Seed);
            var quantities = new long[location.Items.Count][];
            for (int i = 0; i < quantities.Length; i++) quantities[i] = new long[settings.Runs];
            var found = new long[settings.Runs];
            var balances = new long[settings.Runs];
            var experience = new long[settings.Runs];
            var levels = new long[settings.Runs];
            var remainders = new long[settings.Runs];
            var deaths = new long[settings.Runs];
            var enemyDeaths = new double[location.Sources.Count];
            var enemyFailures = new double[location.Sources.Count];
            int completed = 0;

            for (int run = 0; run < settings.Runs; run++)
            {
                if (cancel != null && cancel(run)) throw new OperationCanceledException();
                long xp = 0;
                var playerCombat = settings.PlayerCombatAt(settings.StartLevel);
                double playerHealth = playerCombat.Health;
                long remainder = settings.StartExperience;
                int level = settings.StartLevel;
                long cost = LevelCost(level, settings);
                int runDeaths = 0;
                bool allDefeated = true;
                for (int sourceIndex = 0; sourceIndex < location.Sources.Count; sourceIndex++)
                {
                    var source = location.Sources[sourceIndex];
                    if (source.IsEnemy)
                    {
                        bool defeated = RoundCombatEstimator.Defeat(source.Combat, playerCombat,
                            settings.MaximumAttemptsPerEnemy, random, ref playerHealth, out int count);
                        runDeaths = checked(runDeaths + count);
                        enemyDeaths[sourceIndex] += count;
                        if (!defeated)
                        {
                            allDefeated = false;
                            enemyFailures[sourceIndex]++;
                            continue;
                        }
                    }
                    Collect(source, run, random, quantities, ref xp);
                    remainder = checked(remainder + source.Experience);
                    while (remainder >= cost)
                    {
                        remainder -= cost;
                        level = checked(level + 1);
                        cost = LevelCost(level, settings);
                        // CharacterLevelController восстанавливает здоровье при повышении уровня.
                        playerCombat = settings.PlayerCombatAt(level);
                        playerHealth = playerCombat.Health;
                    }
                }
                if (allDefeated) completed++;

                long money = 0;
                for (int item = 0; item < location.Items.Count; item++)
                    if (location.Items[item].Kind == RoundItemKind.Money)
                        money = checked(money + quantities[item][run]);

                found[run] = money;
                deaths[run] = runDeaths;
                balances[run] = checked(settings.StartMoney + money);
                experience[run] = xp;
                levels[run] = level;
                remainders[run] = remainder;
            }

            var items = new RoundDistribution[quantities.Length];
            for (int i = 0; i < items.Length; i++) items[i] = RoundDistribution.From(quantities[i]);
            for (int i = 0; i < enemyDeaths.Length; i++)
            {
                enemyDeaths[i] /= settings.Runs;
                enemyFailures[i] /= settings.Runs;
            }
            return new RoundSimulationResult
            {
                MoneyFound = RoundDistribution.From(found),
                MoneyLeft = RoundDistribution.From(balances),
                Experience = RoundDistribution.From(experience),
                Level = RoundDistribution.From(levels),
                RemainingExperience = RoundDistribution.From(remainders),
                Items = items,
                Runs = settings.Runs,
                Deaths = RoundDistribution.From(deaths),
                CompletionChance = (double)completed / settings.Runs,
                EnemyDeathMeans = enemyDeaths,
                EnemyFailureChances = enemyFailures
            };
        }

        public static long LevelCost(int level, RoundSimulationSettings settings)
        {
            long value = checked(settings.BaseLevelCost + (long)level * level * settings.QuadraticLevelCost +
                                 ((long)level - 1) * settings.LinearLevelCost);
            if (value <= 0) throw new ArgumentException("Стоимость уровня должна быть положительной.");
            return value;
        }

        private static void Collect(RoundLootSource source, int run, Random random,
            long[][] quantities, ref long experience)
        {
            experience = checked(experience + source.Experience);
            foreach (var drop in source.Drops)
            {
                // Верхняя граница количества включительна, как в CharacterLootDistributer.
                int quantity = (int)((long)drop.Minimum +
                    (long)(random.NextDouble() * ((long)drop.Maximum - drop.Minimum + 1)));
                if (Roll(random, drop.Chance))
                    quantities[drop.ItemIndex][run] = checked(quantities[drop.ItemIndex][run] + quantity);
            }
        }

        private static bool Roll(Random random, double chance)
        {
            return chance >= 1 || (chance > 0 && random.NextDouble() < chance);
        }

        private static void Validate(RoundLocationData location, RoundSimulationSettings settings)
        {
            if (settings.Runs < 1 || settings.Runs > MaximumRuns)
                throw new ArgumentException($"Число прогонов: от 1 до {MaximumRuns}.");
            if (settings.StartLevel < 1 || settings.StartExperience < 0 || settings.StartMoney < 0)
                throw new ArgumentException("Начальный уровень должен быть положительным, остальные значения — неотрицательными.");
            if (location.Sources.Exists(source => source.IsEnemy))
            {
                settings.PlayerCombatAt(settings.StartLevel);
                if (settings.MaximumAttemptsPerEnemy < 1 || settings.MaximumAttemptsPerEnemy > 100)
                    throw new ArgumentException("Лимит попыток на врага: от 1 до 100.");
            }
            if (settings.BaseLevelCost <= 0 || settings.QuadraticLevelCost < 0 || settings.LinearLevelCost < 0)
                throw new ArgumentException("Некорректные коэффициенты стоимости уровня.");
            if (settings.StartExperience >= LevelCost(settings.StartLevel, settings))
                throw new ArgumentException("Начальный остаток опыта должен быть меньше стоимости следующего уровня.");

            long work = location.Items.Count;
            foreach (var source in location.Sources)
            {
                if (source.Experience < 0) throw new ArgumentException("Опыт не может быть отрицательным.");
                work = checked(work + source.Drops.Count + 1);
                if (source.IsEnemy)
                {
                    var combat = source.Combat;
                    if (combat == null || combat.Error != null || !PositiveFinite(combat.Health))
                        throw new ArgumentException($"{source.Name}: {combat?.Error ?? "не заданы боевые данные"}.");
                    ValidateChance(combat.DodgeChance);
                    if (combat.DodgeChance >= 1) throw new ArgumentException($"{source.Name}: при 100% уклонении грубая модель не может оценить бой.");
                    foreach (var attack in combat.Attacks) ValidateAttack(attack);
                    foreach (var attack in combat.Specials) ValidateAttack(attack);
                    work = checked(work + settings.MaximumAttemptsPerEnemy *
                        (combat.Attacks.Count + combat.Specials.Count + 1));
                }
                foreach (var drop in source.Drops)
                {
                    if (drop.ItemIndex < 0 || drop.ItemIndex >= location.Items.Count ||
                        drop.Minimum < 0 || drop.Maximum < drop.Minimum)
                        throw new ArgumentException($"Некорректный лут: {source.Name}.");
                    ValidateChance(drop.Chance);
                }
            }
            if (work * settings.Runs > MaximumWork)
                throw new ArgumentException("Слишком большой расчёт. Уменьшите число прогонов.");
        }

        private static void ValidateChance(double chance)
        {
            if (double.IsNaN(chance) || chance < 0 || chance > 1)
                throw new ArgumentException("Вероятность должна находиться в диапазоне от 0 до 1.");
        }

        private static bool PositiveFinite(double value) => value > 0 && !double.IsInfinity(value) && !double.IsNaN(value);

        private static void ValidateAttack(RoundEnemyAttack attack)
        {
            if (!PositiveFinite(attack.Duration) || double.IsNaN(attack.Damage) || double.IsInfinity(attack.Damage) ||
                attack.Damage < 0 || double.IsNaN(attack.Weight) || double.IsInfinity(attack.Weight) || attack.Weight < 0 ||
                attack.Uses < -1 || double.IsNaN(attack.Interval) || double.IsInfinity(attack.Interval) || attack.Interval < 0 ||
                double.IsNaN(attack.FirstHitDelay) || double.IsInfinity(attack.FirstHitDelay) ||
                attack.FirstHitDelay < -1 || attack.FirstHitDelay > attack.Duration)
                throw new ArgumentException($"Некорректные боевые данные атаки {attack.Name}.");
            ValidateChance(attack.MinimumHealthFraction);
            ValidateChance(attack.MaximumHealthFraction);
            if (attack.MinimumHealthFraction >= attack.MaximumHealthFraction)
                throw new ArgumentException($"Некорректная фаза атаки {attack.Name}.");
            foreach (var effect in attack.Effects)
                if (string.IsNullOrEmpty(effect.Key) || !PositiveFinite(effect.Duration) ||
                    double.IsNaN(effect.DamagePerSecond) || double.IsInfinity(effect.DamagePerSecond) || effect.DamagePerSecond < 0)
                    throw new ArgumentException($"Некорректный эффект атаки {attack.Name}.");
        }
    }
}
