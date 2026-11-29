using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Измеряет и показывает модуль без создания временных объектов и запуска их компонентов.
/// </summary>
internal sealed class ModularBuildingGeometry
{
    private readonly List<(Mesh mesh, Matrix4x4 matrix)> parts = new();
    private Material previewMaterial;

    public ModularBuildingGeometry(GameObject prefab)
    {
        var excluded = new HashSet<Renderer>();
        foreach (LODGroup group in prefab.GetComponentsInChildren<LODGroup>(true))
        {
            LOD[] lods = group.GetLODs();
            for (int i = 1; i < lods.Length; i++)
                foreach (Renderer renderer in lods[i].renderers) excluded.Add(renderer);
            if (lods.Length > 0)
                foreach (Renderer renderer in lods[0].renderers) excluded.Remove(renderer);
        }

        Matrix4x4 root = Matrix4x4.TRS(Vector3.zero, prefab.transform.localRotation, prefab.transform.localScale)
            * prefab.transform.worldToLocalMatrix;
        foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            if (filter.sharedMesh == null || renderer == null || !renderer.enabled || excluded.Contains(renderer)) continue;
            if (!IsActiveBelowRoot(filter.transform, prefab.transform)) continue;
            parts.Add((filter.sharedMesh, root * filter.transform.localToWorldMatrix));
        }
    }

    public bool TryGetBounds(Quaternion rotation, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        Matrix4x4 turn = Matrix4x4.Rotate(rotation);
        foreach (var part in parts)
        {
            Bounds source = part.mesh.bounds;
            Matrix4x4 matrix = turn * part.matrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = source.center + Vector3.Scale(source.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 point = matrix.MultiplyPoint3x4(corner);
                if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                else bounds.Encapsulate(point);
            }
        }
        return found;
    }

    public void Draw(Matrix4x4 buildingMatrix, Vector3 position, Quaternion rotation, Color color)
    {
        if (previewMaterial == null)
        {
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return;
            previewMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            previewMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            previewMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            previewMaterial.SetInt("_Cull", (int)CullMode.Off);
            previewMaterial.SetInt("_ZWrite", 0);
            previewMaterial.SetInt("_ZTest", (int)CompareFunction.LessEqual);
        }
        previewMaterial.SetColor("_Color", color);
        if (!previewMaterial.SetPass(0)) return;
        Matrix4x4 placement = buildingMatrix * Matrix4x4.TRS(position, rotation, Vector3.one);
        foreach (var part in parts)
            for (int submesh = 0; submesh < part.mesh.subMeshCount; submesh++)
                Graphics.DrawMeshNow(part.mesh, placement * part.matrix, submesh);
    }

    public void Dispose()
    {
        if (previewMaterial != null) Object.DestroyImmediate(previewMaterial);
    }

    private static bool IsActiveBelowRoot(Transform child, Transform root)
    {
        for (Transform current = child; current != root; current = current.parent)
            if (!current.gameObject.activeSelf) return false;
        return true;
    }
}
