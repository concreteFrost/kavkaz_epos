using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Рассчитывает позиции на сетке и изменяет только модули выбранной постройки с поддержкой отмены.
/// </summary>
internal static class ModularBuildingPlacement
{
    public const float QuarterTurn = 90f;
    public const float PositionTolerance = 0.001f;

    public static bool CanEdit(ModularBuilding building)
    {
        if (building == null || EditorApplication.isPlayingOrWillChangePlaymode) return false;
        if (!building.gameObject.scene.IsValid() || !building.gameObject.scene.isLoaded) return false;
        if (EditorUtility.IsPersistent(building) || PrefabStageUtility.GetCurrentPrefabStage() != null) return false;
        if (StageUtility.GetStageHandle(building.gameObject) != StageUtility.GetMainStageHandle()) return false;
        if (building.gridStep < ModularBuilding.MinimumStep || building.heightStep < ModularBuilding.MinimumStep) return false;
        Matrix4x4 actual = building.transform.localToWorldMatrix;
        Matrix4x4 expected = Matrix4x4.TRS(building.transform.position, building.transform.rotation, Vector3.one);
        for (int i = 0; i < 16; i++)
            if (Mathf.Abs(actual[i] - expected[i]) > PositionTolerance) return false;
        return true;
    }

    public static bool TryGetPoint(ModularBuilding building, Ray ray, int level, out Vector3 point)
    {
        point = default;
        Vector3 localOrigin = new Vector3(0f, level * building.heightStep, 0f);
        var plane = new Plane(building.transform.up, building.transform.TransformPoint(localOrigin));
        if (!plane.Raycast(ray, out float distance)) return false;
        Vector3 local = building.transform.InverseTransformPoint(ray.GetPoint(distance));
        point = new Vector3(Mathf.Round(local.x / building.gridStep) * building.gridStep,
            localOrigin.y, Mathf.Round(local.z / building.gridStep) * building.gridStep);
        return true;
    }

    public static Vector3 GetOffset(Bounds bounds, bool alignBottom, Vector3 correction)
    {
        return correction - (alignBottom ? new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) : Vector3.zero);
    }

    public static int GetRepeatCells(float size, float gridStep)
    {
        return Mathf.Max(1, Mathf.CeilToInt((size - PositionTolerance) / gridStep));
    }

    public static bool IsDuplicate(ModularBuilding building, GameObject prefab, Vector3 position, Quaternion rotation)
    {
        foreach (Transform child in building.transform)
        {
            if ((child.localPosition - position).sqrMagnitude > PositionTolerance * PositionTolerance) continue;
            if (Quaternion.Angle(child.localRotation, rotation) > PositionTolerance) continue;
            if (PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) == prefab) return true;
        }
        return false;
    }

    public static GameObject Place(ModularBuilding building, GameObject prefab, Vector3 position, Quaternion rotation)
    {
        Quaternion finalRotation = rotation * prefab.transform.localRotation;
        if (IsDuplicate(building, prefab, position, finalRotation)) return null;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, building.transform);
        Undo.RegisterCreatedObjectUndo(instance, "Установка модуля");
        instance.transform.localPosition = position;
        instance.transform.localRotation = finalRotation;
        instance.transform.localScale = prefab.transform.localScale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        EditorSceneManager.MarkSceneDirty(building.gameObject.scene);
        return instance;
    }

    public static GameObject PickModule(ModularBuilding building, Vector2 mousePosition)
    {
        GameObject picked = HandleUtility.PickGameObject(mousePosition, false);
        if (picked == null || picked == building.gameObject || !picked.transform.IsChildOf(building.transform)) return null;
        Transform module = picked.transform;
        while (module.parent != building.transform) module = module.parent;
        return PrefabUtility.IsAnyPrefabInstanceRoot(module.gameObject) ? module.gameObject : null;
    }
}
