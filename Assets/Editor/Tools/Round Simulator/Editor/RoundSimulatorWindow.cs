using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KavkazEpos.EditorTools.RoundSimulation
{
    public sealed class RoundSimulatorWindow : EditorWindow
    {
        private readonly RoundSimulationSettings settings = new RoundSimulationSettings();
        private List<LevelManager> locations = new List<LevelManager>();
        private LevelManager selected;
        private RoundLocationSnapshot snapshot;
        private RoundSimulationResult result;
        private Vector2 scroll;
        private string error;
        private string snapshotTime;
        private bool stale;
        private bool showSources;
        private bool showWarnings;
        [SerializeField] private int initialLevel = 1;
        [SerializeField] private bool initialLevelAssigned;

        [MenuItem("Tools/Balance Tools/Round Simulator")]
        private static void Open()
        {
            var window = GetWindow<RoundSimulatorWindow>("Round Simulator");
            window.Show();
            window.Focus();
            window.Repaint();
        }

        private void OnEnable()
        {
            minSize = new Vector2(820, 580);
            EditorApplication.hierarchyChanged += MarkStale;
            EditorApplication.projectChanged += MarkStale;
            ObjectChangeEvents.changesPublished += ObjectsChanged;
            Undo.undoRedoPerformed += MarkStale;
            EditorSceneManager.activeSceneChangedInEditMode += ActiveSceneChanged;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            RefreshLocations();
            EditorApplication.delayCall += ReadOnOpen;
        }

        private void ReadOnOpen()
        {
            if (selected != null && !EditorApplication.isPlayingOrWillChangePlaymode) ReadLocation();
            Repaint();
        }

        private void OnFocus() => Repaint();

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= MarkStale;
            EditorApplication.projectChanged -= MarkStale;
            ObjectChangeEvents.changesPublished -= ObjectsChanged;
            Undo.undoRedoPerformed -= MarkStale;
            EditorSceneManager.activeSceneChangedInEditMode -= ActiveSceneChanged;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.delayCall -= ReadOnOpen;
        }

        private void MarkStale()
        {
            stale = true;
            result = null;
            Repaint();
        }

        private void ObjectsChanged(ref ObjectChangeEventStream stream)
        {
            if (stream.length > 0) MarkStale();
        }

        private void ActiveSceneChanged(Scene previous, Scene next)
        {
            selected = null;
            RefreshLocations();
            snapshot = null;
            MarkStale();
        }

        private void PlayModeChanged(PlayModeStateChange state)
        {
            snapshot = null;
            MarkStale();
        }

        private void RefreshLocations()
        {
            locations = OpenRoundLocationReader.FindOpenLocations();
            if (locations.Contains(selected)) return;
            selected = null;
            var active = locations.FindAll(manager => manager.gameObject.scene == SceneManager.GetActiveScene());
            if (active.Count == 1) selected = active[0];
            else if (active.Count == 0 && locations.Count == 1) selected = locations[0];
        }

        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Расчёт выполняется вне Play Mode. Выйдите из игрового режима.", MessageType.Info);
                return;
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawLocation();
            if (snapshot == null || selected == null)
            {
                DrawError();
                EditorGUILayout.EndScrollView();
                return;
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(snapshot.Data.Name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Снимок: {snapshotTime}. Источников: {snapshot.Data.Sources.Count}; точек отдыха: {snapshot.Data.Bonfires}.");
            EditorGUILayout.HelpBox("Грубая оценка последовательности боёв по текущим настройкам игры. Здоровье сохраняется между боями и восстанавливается после смерти или повышения уровня. Обычные атаки героя сведены к урону в секунду. Все попадания врагов считаются успешными; накопительные эффекты оценены сверху. Уклонения героя, блок, лечение, группы и маршрут от костра не учитываются. Целевой баланс Google Sheets ещё не сверяется.", MessageType.Info);
            if (stale) EditorGUILayout.HelpBox("Данные изменились. При расчёте локация будет прочитана заново.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            initialLevel = EditorGUILayout.IntField("Начальный уровень героя", initialLevel);
            settings.Runs = EditorGUILayout.IntField("Количество прогонов", settings.Runs);
            if (EditorGUI.EndChangeCheck())
            {
                initialLevelAssigned = true;
                settings.StartLevel = initialLevel;
                settings.StartExperience = 0;
                result = null;
            }
            if (initialLevel > 0)
            {
                var combat = settings.PlayerCombatAt(initialLevel);
                EditorGUILayout.LabelField($"Герой: уровень {initialLevel}, здоровье {combat.Health:0.##}, урон/с {combat.DamagePerSecond:0.##}.");
            }
            EditorGUILayout.HelpBox("Допущение прокачки: за каждый уровень выше первого по одному очку в здоровье, силу и выносливость. Здоровье и урон пересчитываются по игровым формулам, включая повышения уровня во время прохождения. Выносливость отдельно не моделируется.", MessageType.None);
            if (GUILayout.Button("Рассчитать прохождение")) Calculate();
            DrawError();
            if (result != null) DrawResult();
            DrawSources();
            EditorGUILayout.EndScrollView();
        }

        private void DrawLocation()
        {
            EditorGUILayout.LabelField("Локация из открытой сцены", EditorStyles.boldLabel);
            if (locations.Count > 1)
            {
                var names = new string[locations.Count + 1];
                names[0] = "Выберите LevelManager";
                for (int i = 0; i < locations.Count; i++)
                    names[i + 1] = locations[i] != null ? $"{locations[i].gameObject.scene.name} / {locations[i].name}" : "Объект удалён";
                int current = locations.IndexOf(selected) + 1;
                int next = EditorGUILayout.Popup("LevelManager", current, names);
                if (next != current)
                {
                    selected = next == 0 ? null : locations[next - 1];
                    snapshot = null;
                    result = null;
                    if (selected != null) ReadLocation();
                }
            }
            else if (selected != null) EditorGUILayout.LabelField(selected.gameObject.scene.name);
            if (GUILayout.Button("Обновить данные открытой локации"))
            {
                RefreshLocations();
                if (selected != null) ReadLocation();
                else { snapshot = null; result = null; }
            }
            if (locations.Count == 0) EditorGUILayout.HelpBox("В открытых сценах нет LevelManager. Откройте игровую локацию.", MessageType.Info);
        }

        private void ReadLocation()
        {
            result = null;
            try
            {
                snapshot = OpenRoundLocationReader.Read(selected);
                snapshot.Player = RoundCombatDataReader.FindPlayer();
                RoundCombatDataReader.ReadPlayer(snapshot.Player, settings);
                if (!initialLevelAssigned)
                {
                    initialLevel = settings.StartLevel;
                    initialLevelAssigned = true;
                }
                settings.StartLevel = initialLevel;
                settings.StartExperience = 0;
                snapshotTime = DateTime.Now.ToString("HH:mm:ss");
                stale = false;
                error = null;
            }
            catch (Exception exception)
            {
                snapshot = null;
                error = exception.Message;
            }
        }

        private void Calculate()
        {
            result = null;
            error = null;
            if (stale) ReadLocation();
            if (snapshot == null) return;
            try
            {
                result = RoundSimulationEngine.Run(snapshot.Data, settings, run =>
                    run % 25 == 0 && EditorUtility.DisplayCancelableProgressBar("Round Simulator",
                        $"Расчёт прохождений: {run} / {settings.Runs}", (float)run / settings.Runs));
            }
            catch (OperationCanceledException) { error = "Расчёт отменён."; }
            catch (Exception exception) { error = exception.Message; }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private void DrawResult()
        {
            var assessment = RoundOverallAssessment.Build(snapshot.Data, result);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Общая оценка", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(assessment.Headline, assessment.Warning ? MessageType.Warning : MessageType.Info);
            foreach (string reason in assessment.Reasons) EditorGUILayout.LabelField(reason, EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Результаты: {result.Runs} прогонов", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Нижняя и верхняя границы — 10-й и 90-й процентили. Награды выдаются только за побеждённых врагов. Порядок боёв взят из списка объектов локации; пути и повторная зачистка после смерти не воспроизводятся.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Показатель", GUILayout.MinWidth(260));
                foreach (string title in new[] { "Среднее", "Нижняя", "Медиана", "Верхняя" }) GUILayout.Label(title, GUILayout.Width(100));
            }
            Metric("Расчётные смерти", result.Deaths);
            Metric("Собрано монет", result.MoneyFound);
            Metric("Итоговые монеты", result.MoneyLeft);
            Metric("Получено опыта за убийства", result.Experience);
            Metric("Итоговый уровень", result.Level);
            Metric("Остаток опыта", result.RemainingExperience);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Предметы", EditorStyles.boldLabel);
            for (int i = 0; i < snapshot.Data.Items.Count; i++)
            {
                var count = result.Items[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(snapshot.Data.Items[i].Name, EditorStyles.linkLabel, GUILayout.MinWidth(250))) EditorGUIUtility.PingObject(snapshot.Items[i]);
                    GUILayout.Label($"сред. {count.Mean:0.##}", GUILayout.Width(100));
                    GUILayout.Label($"{count.Low} / {count.Median} / {count.High}", GUILayout.Width(130));
                    GUILayout.Label($"не получен: {count.ZeroChance:P1}", GUILayout.Width(160));
                }
            }
            if (snapshot.Data.Items.Exists(item => item.Kind == RoundItemKind.Experience)) EditorGUILayout.HelpBox("Предметы опыта учтены в добыче, но их использование не моделируется.", MessageType.Info);
            showWarnings = EditorGUILayout.Foldout(showWarnings, $"Замечания к данным: {snapshot.Data.Warnings.Count}", true);
            if (showWarnings) foreach (string warning in snapshot.Data.Warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }

        private void DrawSources()
        {
            showSources = EditorGUILayout.Foldout(showSources, "Враги и источники наград", true);
            if (!showSources) return;
            for (int i = 0; i < snapshot.Data.Sources.Count; i++)
            {
                var source = snapshot.Data.Sources[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(source.Name, EditorStyles.linkLabel, GUILayout.MinWidth(250))) EditorGUIUtility.PingObject(snapshot.Sources[i]);
                    GUILayout.Label(source.IsBoss ? "Босс" : source.IsEnemy ? "Враг" : "Находка", GUILayout.Width(70));
                    if (source.IsEnemy)
                    {
                        int attacks = (source.Combat?.Attacks.Count ?? 0) + (source.Combat?.Specials.Count ?? 0);
                        GUILayout.Label($"здоровье: {source.Combat?.Health:0.##}; атак: {attacks}", GUILayout.Width(230));
                        if (result != null) GUILayout.Label($"смерти: {result.EnemyDeathMeans[i]:0.##}", GUILayout.Width(110));
                    }
                }
            }
        }

        private static void Metric(string label, RoundDistribution value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(label, GUILayout.MinWidth(260));
                GUILayout.Label(value.Mean.ToString("0.##"), GUILayout.Width(100));
                GUILayout.Label(value.Low.ToString(), GUILayout.Width(100));
                GUILayout.Label(value.Median.ToString(), GUILayout.Width(100));
                GUILayout.Label(value.High.ToString(), GUILayout.Width(100));
            }
        }

        private void DrawError()
        {
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
        }
    }
}
