using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace KavkazEpos.EditorTools.RoundSimulation
{
    internal static class RoundCombatDataReader
    {
        public static RoundEnemyCombat Read(Component enemy, BossArenaController arena = null)
        {
            var result = new RoundEnemyCombat();
            var stats = Reference<CharacterStatsController>(enemy, "statsManager");
            if (stats == null || stats.statsSO == null) { result.Error = "не назначены характеристики"; return result; }
            result.Health = new HealthModel(stats.statsSO.baseHealth).CalculateNextLevel(stats.initialHealthLevel);
            double strength = new StrengthModel(stats.statsSO.baseStrength).CalculateNextLevel(stats.initialStrengthLevel);
            var tracker = Reference<EnemyStateTracker>(enemy, "stateTracker");
            var behaviour = tracker != null ? tracker.stats : null;
            var configuration = arena != null && arena.PhaseConfiguration.phases.Count > 0 ? arena.PhaseConfiguration : tracker?.phaseController?.Configuration;
            var phases = configuration?.phases;
            if (behaviour == null || phases == null || phases.Count == 0 || phases[0].profile == null)
            { result.Error = "не назначены параметры поведения или профиль фаз"; return result; }
            var phase = phases[0].profile;
            result.DodgeChance = Mathf.Clamp01(behaviour.initialDodgeChance);
            var tempo = new AggressionHandler(phase.aggression).GetCombatTempo();
            int minCombo = Mathf.Clamp(1, 1, 10);
            int maxCombo = Mathf.Clamp(4, minCombo, 10);
            double pause = (tempo.attackCooldown + tempo.strafeChance * tempo.strafeDuration) / ((minCombo + maxCombo) / 2.0);
            AttackSO set;
            double baseDamage;
            if (enemy is AnimalEnemyServiceLocator)
            {
                var controller = Reference<AnimalCombatController>(enemy, "combatController");
                set = controller != null ? controller.AttackSet : null;
                baseDamage = controller != null ? Number(controller, "baseDamage") : 0;
            }
            else
            {
                var weapon = Weapon(enemy);
                set = weapon != null ? weapon.attackSet : null;
                baseDamage = weapon != null ? weapon.GetBaseDamage() : 0;
            }
            foreach (var replacementSet in phase.overrideAttackSets)
                if (replacementSet != null) { set = replacementSet; break; }
            AddMelee(result, set, baseDamage, strength, pause, Mathf.Clamp01(phase.powerAttackChance));
            if (phases.Count > 1 || phase.overrideAttackSets.Count > 1)
            {
                result.Notes.Add("Обычные атаки и темп оценены по первой фазе и первому набору; смена фаз и наборов пока не моделируется.");
                result.Incomplete = true;
            }
            double knowledge = new KnowledgeModel(stats.statsSO.baseKnowledge).CalculateNextLevel(stats.initialKnowledgeLevel);
            var convertedSpells = new Dictionary<SpellProjectileSO, RoundEnemyAttack>();
            foreach (var entry in phase.spells)
            {
                var spell = entry?.spell;
                if (spell == null || entry.usageChance <= 0f) continue;
                if (spell.requirements != null && !spell.CanEmit(RequiredLevel(stats, spell.requirements.statType))) continue;
                if (convertedSpells.TryGetValue(spell, out var existing)) { existing.Weight = Math.Max(existing.Weight, entry.usageChance); continue; }
                var attack = Spell(result, spell, knowledge, pause);
                if (attack == null) continue;
                attack.Weight = entry.usageChance;
                convertedSpells.Add(spell, attack);
                result.Attacks.Add(attack);
            }
            if (convertedSpells.Count > 0)
            {
                result.Notes.Add("Дистанции выбора магии не моделируются; использованы доступные заклинания первой фазы.");
                result.Incomplete = true;
            }
            AddSpecials(result, configuration, stats);
            if (result.Attacks.Count == 0 && result.Specials.Count == 0)
                result.Error = "не найдено доступных атак с заданной длительностью";
            return result;
        }

        public static PlayerServiceLocator FindPlayer()
        {
            var players = new List<PlayerServiceLocator>();
            var runners = new List<GameRunner>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene)) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    players.AddRange(root.GetComponentsInChildren<PlayerServiceLocator>());
                    runners.AddRange(root.GetComponentsInChildren<GameRunner>());
                }
            }
            if (players.Count == 1) return players[0];
            if (players.Count > 1) throw new ArgumentException("В открытых сценах несколько персонажей игрока: невозможно автоматически определить исходные данные.");
            if (runners.Count == 0)
                foreach (string guid in AssetDatabase.FindAssets("GameRunner t:Prefab"))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    var runner = prefab != null ? prefab.GetComponent<GameRunner>() : null;
                    if (runner != null && runner.playerPrefab != null) runners.Add(runner);
                }
            if (runners.Count != 1 || runners[0].playerPrefab == null)
                throw new ArgumentException("Не удалось однозначно найти персонажа через GameRunner.playerPrefab.");
            var manager = runners[0].playerPrefab.GetComponent<PlayerManager>();
            var player = manager != null ? manager.serviceLocator : null;
            if (player == null) throw new ArgumentException("В префабе игрока отсутствует PlayerServiceLocator.");
            return player;
        }

        public static void ReadPlayer(PlayerServiceLocator player, RoundSimulationSettings settings)
        {
            var stats = player.stats;
            if (stats == null || stats.statsSO == null) throw new ArgumentException("У игрока не назначены характеристики.");
            settings.PlayerHealth = new HealthModel(stats.statsSO.baseHealth).CalculateNextLevel(stats.initialHealthLevel);
            var weapon = Weapon(player);
            if (weapon == null || weapon.attackSet?.attackList == null)
                throw new ArgumentException("У игрока не найден набор обычных атак.");
            double strength = new StrengthModel(stats.statsSO.baseStrength).CalculateNextLevel(stats.initialStrengthLevel);
            double damage = 0;
            double duration = 0;
            foreach (var attack in weapon.attackSet.attackList)
            {
                double seconds = Duration(attack?.animationInfo);
                if (attack == null || seconds <= 0) continue;
                var data = attack.damageData;
                data.SetFinalDamage(weapon.GetBaseDamage(), (float)strength);
                damage += data.finalDamage;
                duration += seconds;
            }
            settings.PlayerDamagePerSecond = duration > 0 ? damage / duration : 0;
            if (settings.PlayerDamagePerSecond <= 0) throw new ArgumentException("По обычным атакам игрока не удалось вычислить положительный урон в секунду.");
            var healthModel = new HealthModel(stats.statsSO.baseHealth);
            var strengthModel = new StrengthModel(stats.statsSO.baseStrength);
            int initialHealth = Math.Max(1, stats.initialHealthLevel);
            int initialStrength = Math.Max(1, stats.initialStrengthLevel);
            double damagePerStrength = settings.PlayerDamagePerSecond / Math.Max(1, strength);
            var combatByLevel = new Dictionary<int, RoundPlayerCombat>();
            settings.PlayerStatsAtLevel = characterLevel =>
            {
                if (combatByLevel.TryGetValue(characterLevel, out var combat)) return combat;
                // Для оценки три очка каждого уровня распределены поровну:
                // здоровье, сила и выносливость. Последняя не ограничивает постоянный урон модели.
                int addedLevels = checked(characterLevel - 1);
                double health = healthModel.CalculateNextLevel(checked(initialHealth + addedLevels));
                double nextStrength = strengthModel.CalculateNextLevel(checked(initialStrength + addedLevels));
                combat = new RoundPlayerCombat(health, damagePerStrength * Math.Max(1, nextStrength));
                combatByLevel.Add(characterLevel, combat);
                return combat;
            };
            var defaults = new CharacterLevelData();
            var level = player.levelController != null ? player.levelController.levelData : null;
            settings.StartLevel = level?.currentCharacterLevel > 0 ? level.currentCharacterLevel : defaults.currentCharacterLevel;
            settings.StartExperience = level != null ? Math.Max(0, level.currentXP) : defaults.currentXP;
            settings.StartMoney = player.moneyManager != null ? (long)player.moneyManager.CurrentBalance : 0;
            settings.BaseLevelCost = defaults.baseLevelCost;
            settings.QuadraticLevelCost = defaults.costMultiplier;
            settings.LinearLevelCost = defaults.linearCostMultiplier;
        }

        private static void AddMelee(RoundEnemyCombat result, AttackSO set, double baseDamage, double strength, double pause, double powerChance)
        {
            if (set == null) return;
            int count = set.attackList?.Count ?? 0;
            if (set.attackList != null)
                foreach (var attack in set.attackList)
                {
                    var converted = Melee(result, attack, baseDamage, strength, pause);
                    if (converted == null) continue;
                    converted.Weight = count > 0 ? (1 - powerChance) / count : 0;
                    result.Attacks.Add(converted);
                }
            var power = Melee(result, set.powerAttack, baseDamage, strength, pause);
            if (power != null)
            {
                power.Name = "Мощная атака";
                power.Weight = powerChance;
                result.Attacks.Add(power);
            }
            else if (count > 0)
                foreach (var attack in result.Attacks) attack.Weight = 1.0 / count;
        }

        private static RoundEnemyAttack Melee(RoundEnemyCombat result, WeaponAttack attack, double baseDamage, double strength, double pause)
        {
            if (attack == null) return null;
            double seconds = Duration(attack.animationInfo);
            if (seconds <= 0)
            {
                result.Notes.Add("Пропущена атака без корректной анимации; оценка неполная.");
                result.Incomplete = true;
                return null;
            }
            var data = attack.damageData;
            data.SetFinalDamage((float)baseDamage, (float)strength);
            var converted = new RoundEnemyAttack
            {
                Name = attack.animationInfo.name,
                Damage = data.finalDamage,
                Duration = seconds + pause,
                FirstHitDelay = seconds * Mathf.Clamp01(attack.animationInfo.hitStartFrame)
            };
            Effects(result, converted, data.statusEffectData);
            return converted;
        }

        private static RoundEnemyAttack Spell(RoundEnemyCombat result, SpellProjectileSO spell, double knowledge, double pause)
        {
            if (spell == null) return null;
            double seconds = Duration(spell.castAnimation);
            if (seconds <= 0 || spell.attackSO == null)
            {
                result.Notes.Add($"{spell.name}: нет корректного времени каста или способа выпуска; способность не оценена.");
                result.Incomplete = true;
                return null;
            }
            int projectiles = spell.attackSO is SingleAttackSO ? 1 : Math.Max(0, spell.amountToSpawn);
            var data = spell.damageData;
            data.SetFinalDamage(spell.GetBaseDamage(), (float)knowledge);
            var attack = new RoundEnemyAttack
            {
                Name = string.IsNullOrWhiteSpace(spell.itemName) ? spell.name : spell.itemName.Trim(),
                Damage = data.finalDamage * projectiles,
                Duration = seconds + pause + Math.Max(0, projectiles - 1) * Math.Max(0, spell.spawnDelay),
                FirstHitDelay = seconds * Mathf.Clamp01(spell.castAnimation.hitStartFrame)
            };
            Effects(result, attack, data.statusEffectData);
            if (projectiles > 1) result.Notes.Add($"{attack.Name}: для грубой оценки предполагается попадание всех {projectiles} снарядов.");
            return attack;
        }

        private static void AddSpecials(RoundEnemyCombat result, EnemyPhaseConfiguration configuration, CharacterStatsController stats)
        {
            var phases = configuration.phases;
            double knowledge = new KnowledgeModel(stats.statsSO.baseKnowledge).CalculateNextLevel(stats.initialKnowledgeLevel);
            for (int i = 0; i < phases.Count; i++)
            {
                var phase = phases[i];
                foreach (var action in phase.specialActions)
                {
                    var move = action.specialMove;
                    if (move == null) continue;
                    if (!(move is SpecialSpellCast cast))
                    {
                        result.Notes.Add($"{phase.debugName}: способность {move.GetType().Name} ({action.debugName}) пока не оценена.");
                        result.Incomplete = true;
                        continue;
                    }
                    var attack = Spell(result, cast.specialSpell, knowledge, 0);
                    if (attack == null) continue;
                    attack.Interval = (action.minCooldown + action.maxCooldown) / 2.0;
                    attack.MinimumHealthFraction = i + 1 < phases.Count ? phases[i + 1].maxActivationValue : 0;
                    attack.MaximumHealthFraction = i == 0 ? 1 : phase.maxActivationValue;
                    attack.Repeat = action.canRepeat;
                    result.Specials.Add(attack);
                }
            }
        }

        private static void Effects(RoundEnemyCombat result, RoundEnemyAttack attack, StatusEffectData data)
        {
            if (data?.effects == null) return;
            foreach (var entry in data.effects)
            {
                var effect = entry?.effect;
                if (effect == null) continue;
                if (effect.statToAffect.ToString() != "Health" || effect.operationType != OperationType.Negative || effect.statOperation != StatModifierOperation.ChangeCurrent)
                {
                    result.Notes.Add($"{attack.Name}: эффект {effect.name} на характеристики не учтён в уроне.");
                    result.Incomplete = true;
                    continue;
                }
                if (effect is ContinuousStatusEffectSO continuous)
                {
                    double duration = continuous.GetDuration(entry.duration);
                    double rate = continuous.GetAmount(entry.amount);
                    if (duration <= 0 || rate <= 0) continue;
                    attack.Effects.Add(new RoundAttackEffect { Key = effect.id, DamagePerSecond = rate, Duration = duration });
                    if (continuous.useAccumulation)
                        result.Notes.Add($"{effect.name}: накопление упрощено до немедленной активации — верхняя оценка опасности.");
                }
                else attack.Damage += Math.Max(0, entry.amount);
            }
        }

        private static WeaponSO Weapon(Component owner)
        {
            var inventory = Reference<CharacterWeaponInventory>(owner, "weaponInventory");
            if (inventory?.initialWeapon != null)
                return inventory.initialWeapon.GetComponent<Weapon>()?.WeaponData();
            var setter = Reference<HumanoidWeaponSetter>(owner, "weaponSetter");
            return setter != null ? Reference<WeaponSO>(setter, "meleeData.barehandsData") : null;
        }

        private static int RequiredLevel(CharacterStatsController stats, StatType type)
        {
            switch (type)
            {
                case StatType.Health: return stats.initialHealthLevel;
                case StatType.Stamina: return stats.initialStaminaLevel;
                case StatType.Strength: return stats.initialStrengthLevel;
                case StatType.Knowledge: return stats.initialKnowledgeLevel;
                default: return 0;
            }
        }

        private static double Duration(AnimationInfoSO animation) =>
            animation?.clip != null && animation.animationSpeed > 0 ? animation.clip.length / animation.animationSpeed : 0;

        private static double Number(Object source, string name)
        {
            using (var serialized = new SerializedObject(source)) return serialized.FindProperty(name)?.floatValue ?? 0;
        }

        private static T Reference<T>(Object source, string name) where T : Object
        {
            using (var serialized = new SerializedObject(source)) return serialized.FindProperty(name)?.objectReferenceValue as T;
        }
    }
}
