using UnityEditor;
using UnityEngine;

/// <summary>
/// Позволяет расставить точки барьера на поверхности и построить коллайдеры по кнопке.
/// </summary>
[CustomEditor(typeof(RockBarrier))]
public sealed class RockBarrierEditor : Editor
{
    private const float PointHandleScale = 0.08f;
    private const float LineWidth = 2f;
    private bool editing;
    private int selectedPoint = -1;

    [MenuItem("GameObject/3D Object/Rock Barrier", false, 10)]
    private static void CreateBarrier()
    {
        var go = new GameObject("Rock Barrier");
        Undo.RegisterCreatedObjectUndo(go, "Создание барьера скал");
        Undo.AddComponent<RockBarrier>(go);
        Selection.activeGameObject = go;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var barrier = (RockBarrier)target;
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            editing = GUILayout.Toggle(editing, "Редактировать точки в Scene", "Button");
            EditorGUILayout.HelpBox("Shift + ЛКМ по поверхности — добавить точку. Нажмите на точку для перемещения. Delete — удалить точку, Escape — закончить. После изменений нажмите «Построить / обновить».", MessageType.Info);
            EditorGUILayout.LabelField($"Точек: {barrier.Points.Count}    Коллайдеров: {barrier.GeneratedColliders.Count}");
            using (new EditorGUI.DisabledScope(barrier.Points.Count < 2))
            {
                if (GUILayout.Button("Построить / обновить")) RockBarrierBuilder.Rebuild(barrier);
            }
        }
    }

    private void OnSceneGUI()
    {
        if (!editing || Application.isPlaying) return;
        var barrier = (RockBarrier)target;
        Event current = Event.current;
        if (current.type == EventType.Layout) HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
        {
            editing = false;
            current.Use();
            Repaint();
            return;
        }
        if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Delete)
        {
            if (selectedPoint >= 0 && selectedPoint < barrier.Points.Count)
            {
                Undo.RecordObject(barrier, "Удаление точки барьера");
                barrier.Points.RemoveAt(selectedPoint);
                selectedPoint = -1;
                RecordPointChange(barrier);
            }
            current.Use();
        }
        if (current.type == EventType.MouseDown && current.button == 0 && current.shift && !current.alt)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(current.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float closest = float.PositiveInfinity;
            Vector3 position = default;
            foreach (RaycastHit hit in hits)
            {
                if (barrier.GeneratedRoot != null && hit.transform.IsChildOf(barrier.GeneratedRoot)) continue;
                if (hit.distance >= closest) continue;
                closest = hit.distance;
                position = hit.point;
            }
            if (!float.IsPositiveInfinity(closest))
            {
                Undo.RecordObject(barrier, "Добавление точки барьера");
                barrier.Points.Add(barrier.transform.InverseTransformPoint(position));
                selectedPoint = barrier.Points.Count - 1;
                RecordPointChange(barrier);
            }
            current.Use();
        }

        using (new Handles.DrawingScope(barrier.color))
        {
            for (int i = 0; i < barrier.Points.Count; i++)
            {
                Vector3 position = barrier.transform.TransformPoint(barrier.Points[i]);
                float size = HandleUtility.GetHandleSize(position) * PointHandleScale;
                if (Handles.Button(position, Quaternion.identity, size, size, Handles.SphereHandleCap)) selectedPoint = i;
            }
            if (selectedPoint < 0 || selectedPoint >= barrier.Points.Count) return;
            Vector3 previous = barrier.transform.TransformPoint(barrier.Points[selectedPoint]);
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(previous, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(barrier, "Перемещение точки барьера");
                barrier.Points[selectedPoint] = barrier.transform.InverseTransformPoint(moved);
                RecordPointChange(barrier);
            }
        }
    }

    private void RecordPointChange(RockBarrier barrier)
    {
        PrefabUtility.RecordPrefabInstancePropertyModifications(barrier);
        EditorUtility.SetDirty(barrier);
        SceneView.RepaintAll();
        Repaint();
    }

    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    private static void DrawBarrier(RockBarrier barrier, GizmoType gizmoType)
    {
        if (!barrier.enabled || SceneView.currentDrawingSceneView == null) return;
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        foreach (BoxCollider collider in barrier.GeneratedColliders)
        {
            if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy) continue;
            Gizmos.matrix = collider.transform.localToWorldMatrix;
            Gizmos.color = new Color(barrier.color.r, barrier.color.g, barrier.color.b, barrier.fillOpacity);
            Gizmos.DrawCube(collider.center, collider.size);
            Gizmos.color = barrier.color;
            Gizmos.DrawWireCube(collider.center, collider.size);
        }
        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;

        if ((gizmoType & GizmoType.Selected) == 0) return;
        using (new Handles.DrawingScope(barrier.color, barrier.transform.localToWorldMatrix))
        {
            for (int i = 1; i < barrier.Points.Count; i++)
                Handles.DrawLine(barrier.Points[i - 1], barrier.Points[i], LineWidth);
            if (barrier.closed && barrier.Points.Count > 2)
                Handles.DrawLine(barrier.Points[barrier.Points.Count - 1], barrier.Points[0], LineWidth);
        }
    }
}
