using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.TerrainTools;
using UnityEditorInternal;
using UnityEngine;

/// <summary>Дополняет выбор высоты Set Height по Ctrl + клику выбором поверхности меша.</summary>
[InitializeOnLoad]
internal static class TerrainSetHeightObjectSampler
{
    private delegate bool IntersectMesh(Ray ray, Mesh mesh, Matrix4x4 matrix, out RaycastHit hit);

    private const BindingFlags StaticMethods = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const string BuiltInToolName = "UnityEditor.TerrainTools.SetHeightTool";
    private const string PackageToolName = "UnityEditor.TerrainTools.SetHeightToolOvl";
    private static readonly int ControlHint = "TerrainSetHeightObjectSampler".GetHashCode();

    // Unity не предоставляет публичный доступ к активной Terrain-кисти и пересечению меша.
    private static readonly Func<object> GetActiveTerrainTool =
        (Func<object>)typeof(TerrainPaintToolWithOverlaysBase).Assembly
            .GetType("UnityEditor.TerrainInspector")
            ?.GetMethod("GetActiveTerrainTool", StaticMethods)
            ?.CreateDelegate(typeof(Func<object>));

    private static readonly IntersectMesh IntersectRayMesh =
        (IntersectMesh)typeof(HandleUtility)
            .GetMethod("IntersectRayMesh", StaticMethods, null,
                new[] { typeof(Ray), typeof(Mesh), typeof(Matrix4x4), typeof(RaycastHit).MakeByRefType() }, null)
            ?.CreateDelegate(typeof(IntersectMesh));

    static TerrainSetHeightObjectSampler()
    {
        if (GetActiveTerrainTool == null || IntersectRayMesh == null)
        {
            Debug.LogWarning("Выбор высоты Set Height по объекту недоступен в этой версии Unity.");
            return;
        }

        SceneView.beforeSceneGui += OnBeforeSceneGUI;
        AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
    }

    private static void Unsubscribe()
    {
        SceneView.beforeSceneGui -= OnBeforeSceneGUI;
        AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
    }

    private static void OnBeforeSceneGUI(SceneView sceneView)
    {
        Event current = Event.current;
        int control = GUIUtility.GetControlID(ControlHint, FocusType.Passive);

        if (GUIUtility.hotControl == control)
        {
            if (current.type == EventType.MouseUp && current.button == 0)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
            else if (current.type == EventType.MouseDrag)
            {
                if (current.control && !current.alt && !current.shift)
                    TrySampleHeight(current.mousePosition, true);

                // До отпускания мыши жест остаётся выбором высоты, даже если Ctrl уже отпущен.
                current.Use();
            }
            else if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }

            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode || sceneView.in2DMode
            || current.type != EventType.MouseDown || current.button != 0
            || !current.control || current.alt || current.shift || GUIUtility.hotControl != 0)
            return;

        if (!TrySampleHeight(current.mousePosition, false))
            return;

        GUIUtility.hotControl = control;
        current.Use();
    }

    private static bool TrySampleHeight(Vector2 mousePosition, bool includeTerrain)
    {
        var tool = GetActiveTerrainTool() as ScriptableObject;
        if (tool == null)
            return false;

        string toolName = tool.GetType().FullName;
        if (toolName != BuiltInToolName && toolName != PackageToolName)
            return false;

        // Выбор видимого меша учитывает скрытие объектов и не требует коллайдера.
        GameObject picked = HandleUtility.PickGameObject(mousePosition, false);
        if (picked == null)
            return false;

        Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
        RaycastHit hit;
        if (picked.TryGetComponent<Terrain>(out _))
        {
            // Пакет сам обрабатывает Ctrl на Terrain. Встроенная кисть использует Shift,
            // поэтому для неё дополнительно поддерживаем единый выбор по Ctrl.
            if (toolName == PackageToolName && !includeTerrain)
                return false;

            if (!picked.TryGetComponent<TerrainCollider>(out var collider)
                || !collider.Raycast(ray, out hit, Mathf.Infinity))
                return false;
        }
        else
        {
            if (!picked.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null
                || !IntersectRayMesh(ray, filter.sharedMesh, filter.transform.localToWorldMatrix, out hit))
                return false;
        }

        using (var settings = new SerializedObject(tool))
        {
            SerializedProperty targetHeight = settings.FindProperty("m_TargetHeight");
            if (targetHeight == null)
                return false;

            // В обоих инструментах поле хранит мировую высоту, включая режим Local в интерфейсе.
            targetHeight.floatValue = hit.point.y;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        if (toolName == PackageToolName)
            tool.GetType().GetMethod("SaveSetting", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(tool, null);

        InternalEditorUtility.RepaintAllViews();
        return true;
    }
}
