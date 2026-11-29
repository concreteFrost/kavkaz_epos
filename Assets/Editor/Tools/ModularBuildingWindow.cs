using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Управляет палитрой модулей и сборкой постройки мышью в окне сцены.
/// </summary>
public sealed class ModularBuildingWindow : EditorWindow
{
    private const string DefaultFolder = "Assets/Art/Shared/Prefabs/Buildings/Ruined Walls";
    private const int GridRadius = 12;
    private const int MaximumRowCount = 128;
    private const float TileWidth = 110f;
    private const float TileHeight = 94f;
    private static readonly string[] Modes = { "Добавить", "Удалить" };
    private static readonly Color PreviewColor = new(0.2f, 0.8f, 1f, 0.4f);

    [Serializable]
    private sealed class Module
    {
        [NonSerialized] public GameObject prefab;
        public bool alignBottom = true;
        public Vector3 correction;
        public Vector2Int repeatCells;
    }

    [SerializeField] private ModularBuilding building;
    [SerializeField] private DefaultAsset folder;
    [SerializeField] private List<Module> modules = new();
    [SerializeField] private int selected;
    [SerializeField] private int level;
    [SerializeField] private Quaternion rotation = Quaternion.identity;
    [SerializeField] private int mode;
    [SerializeField] private string search = "";
    [SerializeField] private bool advanced;
    [SerializeField] private Vector2 scroll;
    [SerializeField] private int unavailableModules;
    private bool editing;
    private bool dragging;
    private Vector3 dragStart;
    private Vector3 cursor;
    private bool hasCursor;
    private int controlId;
    private ModularBuildingGeometry geometry;
    private GameObject geometryPrefab;
    private readonly List<Vector3> row = new();

    private Module Current => selected >= 0 && selected < modules.Count ? modules[selected] : null;
    private Quaternion Rotation => rotation;
    private static string PreferencesKey => "Kavkaz.ModularBuilding." + Application.dataPath + ".";

    [MenuItem("Tools/Level Design/Modular Building")]
    public static void Open() => GetWindow<ModularBuildingWindow>("Modular Building");

    private void OnEnable()
    {
        minSize = new Vector2(380f, 560f);
        SceneView.duringSceneGui += OnSceneGUI;
        Undo.undoRedoPerformed += OnUndo;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (folder == null) folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(EditorPrefs.GetString(PreferencesKey + "Folder", DefaultFolder));
        ReloadPalette();
    }

    private void OnDisable()
    {
        StopEditing();
        SceneView.duringSceneGui -= OnSceneGUI;
        Undo.undoRedoPerformed -= OnUndo;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        geometry?.Dispose();
        geometry = null;
        geometryPrefab = null;
    }

    private void OnUndo() { CancelDrag(); SceneView.RepaintAll(); Repaint(); }
    private void OnPlayModeChanged(PlayModeStateChange state) => StopEditing();

    private void OnGUI()
    {
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        using (var view = new EditorGUILayout.ScrollViewScope(scroll))
        {
            scroll = view.scrollPosition;
            EditorGUI.BeginChangeCheck();
            var next = (ModularBuilding)EditorGUILayout.ObjectField("Постройка", building, typeof(ModularBuilding), true);
            if (EditorGUI.EndChangeCheck()) { StopEditing(); building = next; }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Новая постройка")) CreateBuilding();
                using (new EditorGUI.DisabledScope(building == null))
                    if (GUILayout.Button("Показать")) { Selection.activeGameObject = building.gameObject; SceneView.lastActiveSceneView?.FrameSelected(); }
            }
            DrawGridSettings();
            bool canEdit = ModularBuildingPlacement.CanEdit(building);
            if (building != null && !canEdit)
                EditorGUILayout.HelpBox("Нужна постройка в обычной сцене с масштабом 1 по всем осям, включая родителей, и положительными шагами сетки.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(!canEdit))
            {
                EditorGUI.BeginChangeCheck();
                int nextMode = GUILayout.Toolbar(mode, Modes);
                if (EditorGUI.EndChangeCheck()) { CancelDrag(); mode = nextMode; }
                bool nextEditing = GUILayout.Toggle(editing, editing ? "Завершить сборку (Esc)" : "Начать сборку в Scene", "Button", GUILayout.Height(30f));
                if (nextEditing != editing) { StopEditing(); editing = nextEditing; SceneView.RepaintAll(); }
            }
            EditorGUILayout.HelpBox("ЛКМ — поставить; протяните мышью — ряд. R — поворот вокруг вертикали. Esc — завершить. Alt + мышь — навигация. Ctrl+Z — отмена.", MessageType.Info);
            DrawModuleControls();
            DrawPalette();
        }
    }

    private void DrawGridSettings()
    {
        if (building == null) return;
        using var settings = new SerializedObject(building);
        settings.Update();
        EditorGUILayout.PropertyField(settings.FindProperty(nameof(ModularBuilding.gridStep)), new GUIContent("Шаг сетки, м"));
        EditorGUILayout.PropertyField(settings.FindProperty(nameof(ModularBuilding.heightStep)), new GUIContent("Шаг высоты, м"));
        if (settings.ApplyModifiedProperties()) { CancelDrag(); SceneView.RepaintAll(); }
        EditorGUI.BeginChangeCheck();
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Уровень", GUILayout.Width(65f));
            if (GUILayout.Button("−", GUILayout.Width(28f))) level--;
            level = EditorGUILayout.IntField(level);
            if (GUILayout.Button("+", GUILayout.Width(28f))) level++;
        }
        if (EditorGUI.EndChangeCheck()) { CancelDrag(); SceneView.RepaintAll(); }
    }

    private void DrawModuleControls()
    {
        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Положить: X +90°")) Rotate(Vector3Int.right);
            if (GUILayout.Button("Развернуть: Y +90°")) Rotate(Vector3Int.up);
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Наклонить: Z +90°")) Rotate(new Vector3Int(0, 0, 1));
            if (GUILayout.Button("Сбросить поворот")) { rotation = Quaternion.identity; CancelDrag(); SceneView.RepaintAll(); }
        }
        Vector3 angles = rotation.eulerAngles;
        EditorGUILayout.LabelField($"Поворот: X {angles.x:0}°   Y {angles.y:0}°   Z {angles.z:0}°");
        EnsureGeometry();
        if (Current == null || geometry == null) return;
        if (!geometry.TryGetBounds(Rotation, out Bounds bounds))
        {
            EditorGUILayout.HelpBox("Для этого префаба не найдены активные статические меши. Выберите другой модуль.", MessageType.Warning);
            return;
        }
        EditorGUILayout.LabelField($"Размер после поворота: {bounds.size.x:0.###} × {bounds.size.y:0.###} × {bounds.size.z:0.###} м");
        advanced = EditorGUILayout.Foldout(advanced, "Дополнительно: привязка модуля", true);
        if (!advanced) return;
        EditorGUI.BeginChangeCheck();
        Current.alignBottom = EditorGUILayout.Toggle(new GUIContent("По нижнему центру", "Выравнивает низ и центр геометрии после поворота. Выключите для размещения по исходному pivot."), Current.alignBottom);
        Current.correction = EditorGUILayout.Vector3Field("Поправка в осях постройки, м", Current.correction);
        Vector2Int cells = EditorGUILayout.Vector2IntField("Шаг ряда X/Z, клеток", Current.repeatCells);
        Current.repeatCells = new Vector2Int(Mathf.Max(0, cells.x), Mathf.Max(0, cells.y));
        EditorGUILayout.HelpBox("Нулевой шаг ряда подбирается по размеру модуля с округлением вверх до сетки. Для неровных руин стык можно уточнить вручную. Настройки модуля общие для его поворотов.", MessageType.None);
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetString(GetModuleKey(Current.prefab), JsonUtility.ToJson(Current));
            CancelDrag(); SceneView.RepaintAll();
        }
    }

    private void DrawPalette()
    {
        EditorGUILayout.Space();
        EditorGUI.BeginChangeCheck();
        folder = (DefaultAsset)EditorGUILayout.ObjectField("Папка модулей", folder, typeof(DefaultAsset), false);
        if (EditorGUI.EndChangeCheck())
        {
            StopEditing();
            EditorPrefs.SetString(PreferencesKey + "Folder", AssetDatabase.GetAssetPath(folder));
            ReloadPalette();
        }
        if (GUILayout.Button("Обновить палитру")) { CancelDrag(); ReloadPalette(); }
        search = EditorGUILayout.TextField("Поиск", search);
        int columns = Mathf.Max(1, Mathf.FloorToInt((position.width - 30f) / TileWidth));
        int column = 0;
        if (unavailableModules > 0)
            EditorGUILayout.HelpBox($"Не удалось загрузить префабы: {unavailableModules}. Проверьте наличие их исходных моделей и ссылки в выбранной папке.", MessageType.Warning);
        if (modules.Count == 0) EditorGUILayout.HelpBox("Выберите папку с префабами модулей. Вложенные папки тоже попадут в палитру.", MessageType.Info);
        EditorGUILayout.BeginHorizontal();
        for (int i = 0; i < modules.Count; i++)
        {
            GameObject prefab = modules[i].prefab;
            if (prefab == null || prefab.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (column == columns) { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); column = 0; }
            Texture preview = AssetPreview.GetAssetPreview(prefab);
            if (preview == null) { preview = AssetPreview.GetMiniThumbnail(prefab); if (AssetPreview.IsLoadingAssetPreview(prefab.GetInstanceID())) Repaint(); }
            Color previous = GUI.backgroundColor;
            if (i == selected) GUI.backgroundColor = Color.cyan;
            string label = ObjectNames.NicifyVariableName(prefab.name.Replace("_prefab", ""));
            var content = new GUIContent(label, preview, prefab.name);
            if (GUILayout.Button(content, new GUIStyle(GUI.skin.button) { imagePosition = ImagePosition.ImageAbove, wordWrap = true }, GUILayout.Width(TileWidth), GUILayout.Height(TileHeight)))
            {
                selected = i;
                CancelDrag();
                EnsureGeometry();
                SceneView.RepaintAll();
            }
            GUI.backgroundColor = previous;
            column++;
        }
        EditorGUILayout.EndHorizontal();
    }

    private void ReloadPalette()
    {
        GameObject previous = Current?.prefab;
        string path = AssetDatabase.GetAssetPath(folder);
        var next = new List<Module>();
        unavailableModules = 0;
        if (AssetDatabase.IsValidFolder(path))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { path }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab == null) { unavailableModules++; continue; }
                Module module = modules.Find(item => item.prefab == prefab);
                if (module == null)
                {
                    string saved = EditorPrefs.GetString(GetModuleKey(prefab), "");
                    module = string.IsNullOrEmpty(saved) ? new Module() : JsonUtility.FromJson<Module>(saved);
                    module.prefab = prefab;
                }
                next.Add(module);
            }
        }
        next.Sort((a, b) => string.Compare(a.prefab.name, b.prefab.name, StringComparison.OrdinalIgnoreCase));
        modules = next;
        selected = Mathf.Max(0, modules.FindIndex(module => module.prefab == previous));
        geometry?.Dispose();
        geometry = null;
        geometryPrefab = null;
        EnsureGeometry();
    }

    private void EnsureGeometry()
    {
        GameObject prefab = Current?.prefab;
        if (prefab == geometryPrefab) return;
        geometry?.Dispose();
        geometryPrefab = prefab;
        geometry = prefab != null ? new ModularBuildingGeometry(prefab) : null;
    }

    private static string GetModuleKey(GameObject prefab) => PreferencesKey + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab));

    private void CreateBuilding()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null) { ShowNotification(new GUIContent("Откройте обычную сцену")); return; }
        StopEditing();
        var go = new GameObject("Modular Building");
        Undo.RegisterCreatedObjectUndo(go, "Создание модульной постройки");
        if (SceneView.lastActiveSceneView != null) go.transform.position = SceneView.lastActiveSceneView.pivot;
        building = Undo.AddComponent<ModularBuilding>(go);
        level = 0;
        Selection.activeGameObject = go;
        SceneView.RepaintAll();
    }

    private void Rotate(Vector3Int axis)
    {
        rotation = Quaternion.AngleAxis(ModularBuildingPlacement.QuarterTurn, axis) * rotation;
        CancelDrag();
        SceneView.RepaintAll();
        Repaint();
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (!editing) return;
        if (!ModularBuildingPlacement.CanEdit(building)) { StopEditing(); Repaint(); return; }
        Event current = Event.current;
        controlId = GUIUtility.GetControlID(FocusType.Passive);
        if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
        {
            if (dragging) CancelDrag(); else StopEditing();
            current.Use(); Repaint(); return;
        }
        if (current.type == EventType.KeyDown && current.keyCode == KeyCode.R && !current.alt && !current.control && !current.command)
        { Rotate(Vector3Int.up); current.Use(); }
        if (current.type == EventType.Layout && !current.alt) HandleUtility.AddDefaultControl(controlId);
        hasCursor = ModularBuildingPlacement.TryGetPoint(building, HandleUtility.GUIPointToWorldRay(current.mousePosition), level, out cursor);
        if (current.alt)
        {
            if (dragging) CancelDrag();
            return;
        }
        EnsureGeometry();
        bool valid = geometry != null && geometry.TryGetBounds(Rotation, out _);
        if (current.type == EventType.MouseDown && current.button == 0 && HandleUtility.nearestControl == controlId)
        {
            if (mode == 1)
            {
                GameObject module = ModularBuildingPlacement.PickModule(building, current.mousePosition);
                if (module != null) Undo.DestroyObjectImmediate(module);
            }
            else if (hasCursor && valid)
            {
                dragStart = cursor; dragging = true; GUIUtility.hotControl = controlId;
            }
            current.Use();
        }
        if (current.type == EventType.MouseDrag && dragging) { current.Use(); sceneView.Repaint(); }
        if (current.type == EventType.MouseUp && current.button == 0 && dragging)
        {
            if (hasCursor && valid) PlaceRow();
            CancelDrag(); current.Use();
        }
        if (current.type == EventType.MouseMove) sceneView.Repaint();
        if (current.type != EventType.Repaint || !hasCursor) return;
        DrawGrid();
        if (mode == 0 && valid) DrawPreview();
        else if (mode == 1)
        {
            GameObject module = ModularBuildingPlacement.PickModule(building, current.mousePosition);
            if (module != null) Handles.Label(module.transform.position, "Щелчок — удалить модуль");
        }
    }

    private void BuildRow(Bounds bounds)
    {
        row.Clear();
        Vector3 start = dragging ? dragStart : cursor;
        Vector3 delta = cursor - start;
        bool alongX = Mathf.Abs(delta.x) >= Mathf.Abs(delta.z);
        int configured = alongX ? Current.repeatCells.x : Current.repeatCells.y;
        float size = alongX ? bounds.size.x : bounds.size.z;
        int cells = configured > 0 ? configured : ModularBuildingPlacement.GetRepeatCells(size, building.gridStep);
        float spacing = cells * building.gridStep;
        float distance = alongX ? delta.x : delta.z;
        int count = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(distance) / spacing) + 1, 1, MaximumRowCount);
        Vector3 direction = (alongX ? Vector3.right : Vector3.forward) * Mathf.Sign(distance);
        for (int i = 0; i < count; i++) row.Add(start + direction * (i * spacing));
    }

    private void PlaceRow()
    {
        geometry.TryGetBounds(Rotation, out Bounds bounds);
        BuildRow(bounds);
        Vector3 offset = ModularBuildingPlacement.GetOffset(bounds, Current.alignBottom, Current.correction);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Установка ряда модулей");
        try
        {
            foreach (Vector3 point in row) ModularBuildingPlacement.Place(building, Current.prefab, point + offset, Rotation);
        }
        finally { Undo.CollapseUndoOperations(group); }
    }

    private void DrawPreview()
    {
        geometry.TryGetBounds(Rotation, out Bounds bounds);
        BuildRow(bounds);
        Vector3 offset = ModularBuildingPlacement.GetOffset(bounds, Current.alignBottom, Current.correction);
        foreach (Vector3 point in row) geometry.Draw(building.transform.localToWorldMatrix, point + offset, Rotation, PreviewColor);
        Handles.Label(building.transform.TransformPoint(cursor), $"{Current.prefab.name} · {row.Count} шт. · уровень {level}" + (row.Count == MaximumRowCount ? " (предел ряда)" : ""));
    }

    private void DrawGrid()
    {
        using (new Handles.DrawingScope(new Color(0.5f, 0.75f, 1f, 0.3f), building.transform.localToWorldMatrix))
        {
            float radius = GridRadius * building.gridStep;
            for (int i = -GridRadius; i <= GridRadius; i++)
            {
                float step = i * building.gridStep;
                Handles.DrawLine(cursor + new Vector3(-radius, 0f, step), cursor + new Vector3(radius, 0f, step));
                Handles.DrawLine(cursor + new Vector3(step, 0f, -radius), cursor + new Vector3(step, 0f, radius));
            }
        }
    }

    private void CancelDrag()
    {
        if (dragging && GUIUtility.hotControl == controlId) GUIUtility.hotControl = 0;
        dragging = false;
    }

    private void StopEditing()
    {
        CancelDrag(); editing = false; hasCursor = false;
        SceneView.RepaintAll();
    }
}
