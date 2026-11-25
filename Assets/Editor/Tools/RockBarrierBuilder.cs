using UnityEditor;
using UnityEngine;

/// <summary>
/// Создаёт и обновляет обычные BoxCollider по линии без вычислений во время игры.
/// </summary>
public static class RockBarrierBuilder
{
    private const string UndoName = "Построение барьера скал";
    private const float MinimumSegmentLength = 0.01f;

    public static int Rebuild(RockBarrier barrier)
    {
        if (Application.isPlaying || barrier.Points.Count < 2) return 0;
        if (barrier.height <= 0f || barrier.thickness <= 0f || barrier.groundDepth < 0f || barrier.terrainSampleSpacing <= 0f) return 0;
        if (barrier.GeneratedRoot != null && barrier.GeneratedRoot.parent != barrier.transform)
        {
            Debug.LogWarning("Папка коллайдеров перемещена из барьера. Верните её на место перед обновлением.", barrier);
            return 0;
        }
        foreach (BoxCollider collider in barrier.GeneratedColliders)
        {
            if (collider == null || collider.transform.parent == barrier.GeneratedRoot) continue;
            Debug.LogWarning("Созданный коллайдер перемещён из папки барьера. Верните его на место перед обновлением.", barrier);
            return 0;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        Undo.RegisterCompleteObjectUndo(barrier, UndoName);

        try
        {
            if (barrier.GeneratedRoot != null)
            {
                Undo.RecordObject(barrier.GeneratedRoot, UndoName);
                barrier.GeneratedRoot.localPosition = Vector3.zero;
                barrier.GeneratedRoot.localRotation = Quaternion.identity;
                barrier.GeneratedRoot.localScale = Vector3.one;
                PrefabUtility.RecordPrefabInstancePropertyModifications(barrier.GeneratedRoot);
            }
            Terrain[] terrains = Terrain.activeTerrains;
            int segmentCount = barrier.closed && barrier.Points.Count > 2 ? barrier.Points.Count : barrier.Points.Count - 1;
            int colliderCount = 0;
            for (int i = 0; i < segmentCount; i++)
            {
                Vector3 start = barrier.Points[i];
                Vector3 end = barrier.Points[(i + 1) % barrier.Points.Count];
                Vector2 heights = GetGroundHeights(barrier, start, end, terrains);
                if (!TryGetSegment(start, end, heights.x - barrier.groundDepth, heights.y + barrier.height,
                    barrier.thickness, out Vector3 center, out Vector3 size, out float yaw)) continue;

                BoxCollider collider = GetOrCreateCollider(barrier, colliderCount);
                Undo.RecordObject(collider.transform, UndoName);
                Undo.RecordObject(collider, UndoName);
                Undo.RecordObject(collider.gameObject, UndoName);
                collider.transform.localPosition = center;
                collider.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                collider.transform.localScale = Vector3.one;
                collider.center = Vector3.zero;
                collider.size = size;
                collider.isTrigger = false;
                collider.enabled = true;
                collider.gameObject.layer = barrier.gameObject.layer;
                collider.gameObject.SetActive(true);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider.gameObject);
                colliderCount++;
            }

            for (int i = barrier.GeneratedColliders.Count - 1; i >= colliderCount; i--)
            {
                BoxCollider collider = barrier.GeneratedColliders[i];
                if (collider != null && collider.transform.parent == barrier.GeneratedRoot)
                    Undo.DestroyObjectImmediate(collider.gameObject);
                barrier.GeneratedColliders.RemoveAt(i);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(barrier);
            EditorUtility.SetDirty(barrier);
            SceneView.RepaintAll();
            return colliderCount;
        }
        finally
        {
            Undo.CollapseUndoOperations(undoGroup);
        }
    }

    private static BoxCollider GetOrCreateCollider(RockBarrier barrier, int index)
    {
        if (index < barrier.GeneratedColliders.Count)
        {
            BoxCollider existing = barrier.GeneratedColliders[index];
            if (existing != null && existing.transform.parent == barrier.GeneratedRoot) return existing;
        }

        if (barrier.GeneratedRoot == null)
        {
            var root = new GameObject("Colliders");
            Undo.RegisterCreatedObjectUndo(root, UndoName);
            root.transform.SetParent(barrier.transform, false);
            barrier.GeneratedRoot = root.transform;
        }
        var go = new GameObject($"Barrier Segment {index + 1:000}");
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.transform.SetParent(barrier.GeneratedRoot, false);
        BoxCollider collider = Undo.AddComponent<BoxCollider>(go);
        if (index < barrier.GeneratedColliders.Count) barrier.GeneratedColliders[index] = collider;
        else barrier.GeneratedColliders.Add(collider);
        return collider;
    }

    private static Vector2 GetGroundHeights(RockBarrier barrier, Vector3 start, Vector3 end, Terrain[] terrains)
    {
        float minimum = Mathf.Min(start.y, end.y);
        float maximum = Mathf.Max(start.y, end.y);
        Vector3 worldStart = barrier.transform.TransformPoint(start);
        Vector3 worldEnd = barrier.transform.TransformPoint(end);
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(worldStart, worldEnd) / barrier.terrainSampleSpacing));
        for (int i = 0; i <= steps; i++)
        {
            Vector3 position = Vector3.Lerp(worldStart, worldEnd, (float)i / steps);
            foreach (Terrain terrain in terrains)
            {
                if (terrain.terrainData == null) continue;
                Vector3 origin = terrain.GetPosition();
                Vector3 size = terrain.terrainData.size;
                if (position.x < origin.x || position.x > origin.x + size.x || position.z < origin.z || position.z > origin.z + size.z) continue;

                position.y = terrain.SampleHeight(position) + origin.y;
                float localHeight = barrier.transform.InverseTransformPoint(position).y;
                minimum = Mathf.Min(minimum, localHeight);
                maximum = Mathf.Max(maximum, localHeight);
            }
        }
        return new Vector2(minimum, maximum);
    }

    /// <summary>
    /// Рассчитывает вертикальный участок с перекрытием концов, чтобы на стыках не было щелей.
    /// </summary>
    public static bool TryGetSegment(Vector3 start, Vector3 end, float bottom, float top, float thickness,
        out Vector3 center, out Vector3 size, out float yaw)
    {
        Vector3 direction = end - start;
        direction.y = 0f;
        float length = direction.magnitude;
        center = default;
        size = default;
        yaw = 0f;
        if (length < MinimumSegmentLength || top <= bottom || thickness <= 0f) return false;

        center = new Vector3((start.x + end.x) * 0.5f, (bottom + top) * 0.5f, (start.z + end.z) * 0.5f);
        size = new Vector3(thickness, top - bottom, length + thickness);
        yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        return true;
    }
}
