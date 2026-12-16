using System;
using System.Collections.Generic;

namespace KavkazEpos.EditorTools.RoundSimulation
{
    internal sealed class RoundEnemyAttack
    {
        public string Name;
        public double Damage;
        public double Duration;
        public double FirstHitDelay = -1;
        public double Weight = 1;
        public int Uses = -1;
        public double Interval;
        public double MinimumHealthFraction;
        public double MaximumHealthFraction = 1;
        public bool Repeat = true;
        public readonly List<RoundAttackEffect> Effects = new List<RoundAttackEffect>();
    }

    internal sealed class RoundAttackEffect
    {
        public string Key;
        public double DamagePerSecond;
        public double Duration;
    }

    internal sealed class RoundEnemyCombat
    {
        public double Health;
        public double DodgeChance;
        public readonly List<RoundEnemyAttack> Attacks = new List<RoundEnemyAttack>();
        public readonly List<RoundEnemyAttack> Specials = new List<RoundEnemyAttack>();
        public readonly List<string> Notes = new List<string>();
        public string Error;
        public bool Incomplete;
    }

    // Приближённый одиночный бой: постоянный урон героя и атаки из данных врага.
    // Навигация, анимационные окна попадания и решения игрока не воспроизводятся.
    internal static class RoundCombatEstimator
    {
        private const int MaximumEventsPerAttempt = 10000;

        public static bool Defeat(RoundEnemyCombat enemy, RoundPlayerCombat player,
            int maximumAttempts, Random random, ref double playerHealth, out int deaths)
        {
            deaths = 0;
            if (enemy == null || enemy.Error != null)
                throw new ArgumentException(enemy?.Error ?? "Нет боевых данных врага.");
            double damagePerSecond = player.DamagePerSecond * (1 - enemy.DodgeChance);
            if (damagePerSecond <= 0) return FailAll(maximumAttempts, out deaths);
            double killTime = enemy.Health / damagePerSecond;
            for (int attempt = 0; attempt < maximumAttempts; attempt++)
            {
                if (Survive(enemy, random, killTime, ref playerHealth)) return true;
                deaths++;
                playerHealth = player.Health;
            }
            return false;
        }

        private static bool FailAll(int maximumAttempts, out int deaths)
        {
            deaths = maximumAttempts;
            return false;
        }

        private static bool Survive(RoundEnemyCombat enemy, Random random, double killTime, ref double health)
        {
            double time = 0;
            var effects = new Dictionary<string, ActiveEffect>();
            var uses = new int[enemy.Attacks.Count];
            for (int i = 0; i < uses.Length; i++) uses[i] = enemy.Attacks[i].Uses;
            var specialTimes = new double[enemy.Specials.Count];
            for (int i = 0; i < specialTimes.Length; i++) specialTimes[i] = enemy.Specials[i].Interval;
            RoundEnemyAttack next = Choose(enemy.Attacks, uses, random, out int chosen);
            double regularStart = 0;
            double regularTime = next != null ? FirstHit(next) : double.PositiveInfinity;

            for (int step = 0; step < MaximumEventsPerAttempt; step++)
            {
                int special = -1;
                double nextTime = regularTime;
                for (int i = 0; i < specialTimes.Length; i++)
                {
                    if (double.IsPositiveInfinity(specialTimes[i])) continue;
                    var attack = enemy.Specials[i];
                    double phaseStart = killTime * (1 - attack.MaximumHealthFraction);
                    double candidate = Math.Max(specialTimes[i], phaseStart + FirstHit(attack));
                    double phaseEnd = killTime * (1 - attack.MinimumHealthFraction);
                    if (candidate < nextTime && candidate < phaseEnd)
                    {
                        nextTime = candidate;
                        special = i;
                    }
                }
                double end = Math.Min(nextTime, killTime);
                foreach (var effect in effects.Values)
                    health -= effect.Rate * Math.Max(0, Math.Min(end, effect.Until) - time);
                if (health <= 0) return false;
                if (nextTime >= killTime) return true;
                time = nextTime;
                var hit = special >= 0 ? enemy.Specials[special] : next;
                health -= hit.Damage;
                if (health <= 0) return false;
                foreach (var effect in hit.Effects)
                    effects[effect.Key] = new ActiveEffect { Rate = effect.DamagePerSecond, Until = time + effect.Duration };

                if (special >= 0)
                    specialTimes[special] = hit.Repeat ? time + hit.Interval + hit.Duration : double.PositiveInfinity;
                else
                {
                    if (uses[chosen] > 0) uses[chosen]--;
                    regularStart += hit.Duration;
                    next = Choose(enemy.Attacks, uses, random, out chosen);
                    regularTime = next != null ? regularStart + FirstHit(next) : double.PositiveInfinity;
                }
            }
            throw new ArgumentException("Бой слишком долгий для грубой оценки. Проверьте урон героя и длительности атак.");
        }

        private static RoundEnemyAttack Choose(List<RoundEnemyAttack> attacks, int[] uses,
            Random random, out int index)
        {
            double total = 0;
            for (int i = 0; i < attacks.Count; i++) if (uses[i] != 0) total += attacks[i].Weight;
            index = -1;
            if (total <= 0) return null;
            double choice = random.NextDouble() * total;
            for (int i = 0; i < attacks.Count; i++)
            {
                if (uses[i] == 0 || attacks[i].Weight <= 0) continue;
                index = i;
                choice -= attacks[i].Weight;
                if (choice <= 0) return attacks[i];
            }
            return index >= 0 ? attacks[index] : null;
        }

        private sealed class ActiveEffect
        {
            public double Rate;
            public double Until;
        }

        private static double FirstHit(RoundEnemyAttack attack) =>
            attack.FirstHitDelay >= 0 ? attack.FirstHitDelay : attack.Duration;
    }
}
