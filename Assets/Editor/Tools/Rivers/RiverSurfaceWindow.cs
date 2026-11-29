using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Splines;

/// <summary>
/// Создаёт статическую поверхность реки по кривой без пересчёта геометрии в игре.
/// </summary>
public class RiverSurfaceWindow : EditorWindow
{
    private const string ShaderName = "Kavkaz Epos/Water/Mountain River";
    private const string ProtectedFolder = "Assets/_ThirdParties";
    [SerializeField] private SplineContainer source;
    [SerializeField] private int splineIndex;
    [SerializeField] private float width = 6f;
    [SerializeField] private int segments = 128;
    [SerializeField] private float heightOffset;
    [SerializeField] private Material material;
    [SerializeField] private MeshFilter output;
    [SerializeField] private bool useDepth = true;
    [SerializeField] private bool junctionMode;
    [SerializeField] private RiverSplineSection firstExit = new() { width = 6f, segments = 128 };
    [SerializeField] private RiverSplineSection secondExit = new() { width = 6f, segments = 128 };
    [SerializeField] private float flowTransitionLength = 8f;
    [SerializeField] private float joinTolerance = 0.1f;
    [SerializeField] private Vector2 scrollPosition;

    [MenuItem("Tools/Кавказский эпос/Поверхность реки")]
    public static void Open()
    {
        GetWindow<RiverSurfaceWindow>("Поверхность реки");
    }

    private void OnGUI()
    {
        using (var scroll = new EditorGUILayout.ScrollViewScope(scrollPosition))
        {
            scrollPosition = scroll.scrollPosition;
            DrawContents();
        }
    }

    private void DrawContents()
    {
        junctionMode = EditorGUILayout.Toggle("Развилка: один вход, два выхода", junctionMode);
        EditorGUILayout.HelpBox(
            "Создайте открытую Unity Spline по середине русла: начало — исток, конец — низовье. " +
            "Высоту задают узлы кривой, ширина задаёт расстояние между исходными берегами. " +
            "На широких поворотах петли берегов объединяются во внешний контур без наложения поверхностей. " +
            "После правки кривой постройте поверхность заново. " +
            "Текстуры используют единый мировой масштаб, направление течения задаётся кривой. " +
            "Отрицательная Flow Speed меняет направление.",
            MessageType.Info);
        if (junctionMode) EditorGUILayout.LabelField("Входящее русло", EditorStyles.boldLabel);
        source = (SplineContainer)EditorGUILayout.ObjectField("Кривая русла", source, typeof(SplineContainer), true);
        splineIndex = EditorGUILayout.IntField("Индекс кривой (с нуля)", splineIndex);
        width = EditorGUILayout.FloatField("Ширина, м", width);
        segments = EditorGUILayout.IntField(junctionMode ? "Бюджет сегментов" : "Число сегментов", segments);
        if (junctionMode)
        {
            DrawSection("Первый выходящий рукав", ref firstExit);
            DrawSection("Второй выходящий рукав", ref secondExit);
            flowTransitionLength = EditorGUILayout.FloatField("Длина перехода течения, м", flowTransitionLength);
            joinTolerance = EditorGUILayout.FloatField("Допуск стыковки, м", joinTolerance);
            EditorGUILayout.HelpBox("Входящая кривая заканчивается в узле, обе выходящие начинаются в нём. " +
                "Положение и высота этих точек должны совпадать в пределах допуска. " +
                "Можно использовать три кривые одного Spline Container или отдельные объекты. " +
                "Бюджет сегментов включает контур и общие вершины течения. " +
                "При положительной Flow Speed поток расходится по рукавам. " +
                "Готовая поверхность включает все три русла: прежние отдельные поверхности воды нужно отключить. " +
                "Первый вариант рассчитан на одну Y-развилку без повторных слияний рукавов.", MessageType.Info);
        }
        heightOffset = EditorGUILayout.FloatField("Смещение воды вверх, м", heightOffset);
        material = (Material)EditorGUILayout.ObjectField("Материал воды", material, typeof(Material), false);
        useDepth = EditorGUILayout.Toggle("Глубина в новом материале", useDepth);
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (useDepth && (pipeline == null || !pipeline.supportsCameraDepthTexture))
            EditorGUILayout.HelpBox("Для глубины и пены у препятствий нужна Depth Texture в URP и на камере. " +
                "На мобильном профиле она сейчас выключена. Можно отключить глубину в материале.", MessageType.Warning);
        if (useDepth && pipeline != null && !pipeline.supportsCameraOpaqueTexture)
            EditorGUILayout.HelpBox("Для размытия дна нужна Opaque Texture в URP и на камере. " +
                "Underwater Blur Radius = 0 отключает размытие; затемнение использует только глубину.", MessageType.Info);
        EditorGUILayout.HelpBox("Reflection Strength регулирует отражение окружения. " +
            "По умолчанию используются Reflection Probes и окружение сцены. " +
            "Use Reflection Cubemap позволяет назначить готовую карту только воде, независимо от интенсивности окружения сцены.", MessageType.Info);
        EditorGUILayout.HelpBox("Normal Map и Foam Mask необязательны: без них остаются направленная рябь и полосы пены. " +
            "Для текстур установите Repeat. Контактная пена использует глубину видимых непрозрачных объектов. " +
            "Contact Foam Distance и Strength задают размер и интенсивность каймы, " +
            "Texture Influence — её разрыв текстурой, Contact Foam Edge Fade — затухание у объекта. " +
            "обтекание камней, водопады и слияния рек требуют отдельной подготовки.", MessageType.Info);

        using (new EditorGUI.DisabledScope(Application.isPlaying || source == null))
        {
            if (GUILayout.Button("Создать поверхность и сохранить mesh")) CreateSurface();
            EditorGUILayout.Space();
            output = (MeshFilter)EditorGUILayout.ObjectField("Созданная поверхность", output, typeof(MeshFilter), true);
            using (new EditorGUI.DisabledScope(output == null))
                if (GUILayout.Button("Перестроить mesh выбранной поверхности")) RebuildSurface();
        }
    }

    private void CreateSurface()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"Шейдер {ShaderName} не найден. Дождитесь импорта проекта.");
            return;
        }
        string path = EditorUtility.SaveFilePanelInProject("Сохранить геометрию реки", junctionMode ? "River Junction" : "River Surface", "asset",
            "Выберите папку соответствующей локации.");
        if (string.IsNullOrEmpty(path)) return;
        if (!CanWriteNewAsset(path)) return;
        Vector3 origin = source.transform.position;
        Mesh mesh;
        try { mesh = BuildSelectedSurface(origin); }
        catch (ArgumentException exception) { Debug.LogError(exception.Message); return; }

        AssetDatabase.CreateAsset(mesh, path);
        if (material == null)
        {
            material = new Material(shader) { name = "Mountain River" };
            material.SetFloat("_UseDepth", useDepth ? 1f : 0f);
            if (useDepth) material.EnableKeyword("_RIVER_DEPTH");
            else material.DisableKeyword("_RIVER_DEPTH");
            string materialPath = AssetDatabase.GenerateUniqueAssetPath(
                System.IO.Path.ChangeExtension(path, ".mat"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var surface = new GameObject(junctionMode ? "RiverJunction" : "RiverSurface");
        Undo.RegisterCreatedObjectUndo(surface, "Создать поверхность реки");
        surface.transform.position = origin;
        output = surface.AddComponent<MeshFilter>();
        output.sharedMesh = mesh;
        var renderer = surface.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = surface;
    }

    private void RebuildSurface()
    {
        Mesh existing = output.sharedMesh;
        string path = AssetDatabase.GetAssetPath(existing);
        if (existing == null || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) || IsProtected(path))
        {
            Debug.LogError("Для перестроения нужен отдельный mesh .asset вне Assets/_ThirdParties.");
            return;
        }
        if (!output.transform.localToWorldMatrix.Equals(Matrix4x4.Translate(output.transform.position)))
        {
            Debug.LogError("Перед перестроением поверхность должна иметь мировой поворот 0 и масштаб 1.");
            return;
        }
        Mesh rebuilt;
        try { rebuilt = BuildSelectedSurface(output.transform.position); }
        catch (ArgumentException exception) { Debug.LogError(exception.Message); return; }
        Undo.RegisterCompleteObjectUndo(existing, "Перестроить поверхность реки");
        EditorUtility.CopySerialized(rebuilt, existing);
        DestroyImmediate(rebuilt);
        EditorUtility.SetDirty(existing);
        AssetDatabase.SaveAssets();
    }

    private Mesh BuildSelectedSurface(Vector3 origin)
    {
        if (!junctionMode) return RiverMeshBuilder.Build(source, splineIndex, width, segments, heightOffset, origin);
        var incoming = new RiverSplineSection { source = source, splineIndex = splineIndex, width = width, segments = segments };
        return RiverJunctionBuilder.Build(incoming, firstExit, secondExit, flowTransitionLength, joinTolerance, heightOffset, origin);
    }

    private static void DrawSection(string label, ref RiverSplineSection section)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        section.source = (SplineContainer)EditorGUILayout.ObjectField("Кривая русла", section.source, typeof(SplineContainer), true);
        section.splineIndex = EditorGUILayout.IntField("Индекс кривой (с нуля)", section.splineIndex);
        section.width = EditorGUILayout.FloatField("Ширина, м", section.width);
        section.segments = EditorGUILayout.IntField("Бюджет сегментов", section.segments);
    }

    private static bool CanWriteNewAsset(string path)
    {
        if (!IsProtected(path) && !System.IO.File.Exists(path)) return true;
        Debug.LogError("Выберите новый файл вне Assets/_ThirdParties. Существующие ассеты не перезаписываются.");
        return false;
    }

    private static bool IsProtected(string path)
    {
        return path.Equals(ProtectedFolder, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(ProtectedFolder + "/", StringComparison.OrdinalIgnoreCase);
    }
}
