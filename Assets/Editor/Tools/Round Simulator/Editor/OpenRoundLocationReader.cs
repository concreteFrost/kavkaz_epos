using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KavkazEpos.EditorTools.RoundSimulation
{
    internal sealed class RoundLocationSnapshot
    {
        public LevelManager Manager;
        public readonly RoundLocationData Data = new RoundLocationData();
        public readonly List<Object> Sources = new List<Object>();
        public readonly List<ItemSO> Items = new List<ItemSO>();
        public PlayerServiceLocator Player;
    }

    internal static class OpenRoundLocationReader
    {
        public static List<LevelManager> FindOpenLocations()
        {
            var locations = new List<LevelManager>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) continue;
                foreach (var root in scene.GetRootGameObjects())
                    locations.AddRange(root.GetComponentsInChildren<LevelManager>(true));
            }
            return locations;
        }

        public static RoundLocationSnapshot Read(LevelManager manager)
        {
            if (manager == null || !manager.gameObject.scene.IsValid())
                throw new System.ArgumentException("Выберите LevelManager в открытой сцене.");
            var snapshot = new RoundLocationSnapshot { Manager = manager };
            var biom = Reference<BiomInfoSO>(manager, "biomInfoSO");
            snapshot.Data.Name = biom != null ? biom.biomName : manager.gameObject.scene.name;
            var characters = Reference<CharactersManager>(manager, "charactersManager");
            var loot = Reference<LootManager>(manager, "lootManager");
            var bosses = Reference<BossesManager>(manager, "bossesManager");
            var bonfires = Reference<BonfireManager>(manager, "bonfireManager");

            if (InLocation(characters, snapshot))
            {
                foreach (var enemy in characters.GetComponentsInChildren<EnemyServiceLocator>())
                    AddEnemy(snapshot, enemy, false, enemy.name);
                foreach (var animal in characters.GetComponentsInChildren<AnimalEnemyServiceLocator>())
                    AddEnemy(snapshot, animal, false, animal.name);
                WarnInactive(snapshot, characters, characters.GetComponentsInChildren<EnemyServiceLocator>(true).Length +
                    characters.GetComponentsInChildren<AnimalEnemyServiceLocator>(true).Length,
                    characters.GetComponentsInChildren<EnemyServiceLocator>().Length +
                    characters.GetComponentsInChildren<AnimalEnemyServiceLocator>().Length);
            }
            else snapshot.Data.Warnings.Add("CharactersManager не назначен или находится в другой сцене: обычные враги не учтены.");

            if (InLocation(loot, snapshot))
            {
                foreach (var holder in loot.GetComponentsInChildren<BaseLootHolder>())
                {
                    if (!(holder is StaticLootHolder staticLoot))
                    {
                        snapshot.Data.Warnings.Add($"{holder.name}: неподдерживаемый источник лута {holder.GetType().Name}.");
                        continue;
                    }
                    var source = new RoundLootSource { Name = HierarchyPath(holder.transform, loot.transform) };
                    snapshot.Data.Sources.Add(source);
                    snapshot.Sources.Add(holder);
                    if (staticLoot.lootEntries == null)
                    {
                        snapshot.Data.Warnings.Add($"{source.Name}: список лута не задан.");
                        continue;
                    }
                    foreach (var item in staticLoot.lootEntries)
                    {
                        if (item == null || item.itemSO == null || item.quantity < 1)
                        {
                            snapshot.Data.Warnings.Add($"{source.Name}: пропущена пустая запись или количество меньше 1.");
                            continue;
                        }
                        source.Drops.Add(new RoundDrop
                        {
                            ItemIndex = ItemIndex(snapshot, item.itemSO),
                            Minimum = item.quantity,
                            Maximum = item.quantity,
                            Chance = 1
                        });
                    }
                }
                WarnInactive(snapshot, loot, loot.GetComponentsInChildren<StaticLootHolder>(true).Length,
                    loot.GetComponentsInChildren<StaticLootHolder>().Length);
            }
            else snapshot.Data.Warnings.Add("LootManager не назначен или находится в другой сцене: статические находки не учтены.");

            if (InLocation(bosses, snapshot))
            {
                foreach (var arena in bosses.GetComponentsInChildren<BossArenaController>())
                {
                    var prefab = Reference<GameObject>(arena, "bossPrefab");
                    var boss = prefab != null ? prefab.GetComponent<EnemyServiceLocator>() : null;
                    if (boss == null)
                    {
                        snapshot.Data.Warnings.Add($"{arena.name}: префаб босса не задан или не содержит EnemyServiceLocator на корне.");
                        continue;
                    }
                    AddEnemy(snapshot, boss, true, $"{arena.name} / {prefab.name}", arena);
                }
            }
            else snapshot.Data.Warnings.Add("BossesManager не назначен или находится в другой сцене: создаваемые боссы не учтены.");

            if (InLocation(bonfires, snapshot))
                snapshot.Data.Bonfires = bonfires.GetComponentsInChildren<Bonfire>().Length;
            else snapshot.Data.Warnings.Add("BonfireManager не назначен или находится в другой сцене: точки отдыха не учтены.");
            if (!manager.gameObject.activeInHierarchy)
                snapshot.Data.Warnings.Add("LevelManager находится на неактивном объекте.");
            return snapshot;
        }

        private static void AddEnemy(RoundLocationSnapshot snapshot, Component enemy, bool boss,
            string name, Object selection = null)
        {
            var source = new RoundLootSource { Name = name, IsEnemy = true, IsBoss = boss };
            source.Combat = RoundCombatDataReader.Read(enemy, selection as BossArenaController);
            foreach (string note in source.Combat.Notes) snapshot.Data.Warnings.Add($"{name}: {note}");
            snapshot.Data.Sources.Add(source);
            snapshot.Sources.Add(selection != null ? selection : enemy);
            var points = Reference<PointsEmitter>(enemy, "pointsEmitter");
            var stats = Reference<CharacterStatsController>(enemy, "statsManager");
            if (points != null && stats != null)
                source.Experience = ExperienceRewardFormula.GetReward(stats.experienceReward, stats.InitialLevel);
            else snapshot.Data.Warnings.Add($"{name}: PointsEmitter или статы не назначены, опыт за убийство неизвестен.");
            string field = enemy is EnemyServiceLocator ? "lootDistributer" : "distributer";
            var distributor = Reference<CharacterLootDistributer>(enemy, field);
            var container = distributor != null ? Reference<LootContainerSO>(distributor, "listSO") : null;
            if (container == null || container.possibleItems == null)
            {
                snapshot.Data.Warnings.Add($"{name}: таблица дропа не назначена, награды не учтены.");
                return;
            }
            foreach (var drop in container.possibleItems)
            {
                if (drop == null || drop.itemSO == null)
                {
                    snapshot.Data.Warnings.Add($"{name}: пустая запись дропа пропущена.");
                    continue;
                }
                source.Drops.Add(new RoundDrop
                {
                    ItemIndex = ItemIndex(snapshot, drop.itemSO),
                    Minimum = drop.minQuantity,
                    Maximum = drop.maxQuantity,
                    Chance = drop.dropChance
                });
            }
        }

        private static int ItemIndex(RoundLocationSnapshot snapshot, ItemSO item)
        {
            int index = snapshot.Items.IndexOf(item);
            if (index >= 0) return index;
            snapshot.Items.Add(item);
            snapshot.Data.Items.Add(new RoundItem
            {
                Name = string.IsNullOrWhiteSpace(item.itemName) ? item.name : item.itemName.Trim(),
                Kind = item is MoneyItemSO ? RoundItemKind.Money :
                    item is PointsEmitterItemSO ? RoundItemKind.Experience : RoundItemKind.Item
            });
            return snapshot.Items.Count - 1;
        }

        private static bool InLocation(Component component, RoundLocationSnapshot snapshot)
        {
            return component != null && component.gameObject.scene == snapshot.Manager.gameObject.scene;
        }

        private static T Reference<T>(Object source, string property) where T : Object
        {
            using (var serialized = new SerializedObject(source))
                return serialized.FindProperty(property)?.objectReferenceValue as T;
        }

        private static string HierarchyPath(Transform source, Transform root)
        {
            string path = source.name;
            while (source.parent != null && source.parent != root)
            {
                source = source.parent;
                path = source.name + "/" + path;
            }
            return path;
        }

        private static void WarnInactive(RoundLocationSnapshot snapshot, Component owner, int all, int active)
        {
            if (all > active)
                snapshot.Data.Warnings.Add($"{owner.name}: неактивных объектов не учтено: {all - active}. Условия их включения не моделируются.");
        }
    }
}
