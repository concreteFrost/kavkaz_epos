using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Назначает общие подготовленные меши объектам со смешиванием покрытия.</summary>
internal static class GrassBlendScenePreparation
{
    private const string ShaderPath = "Assets/Shaders/Obstacles/TransparentObjectTriplanar.shadergraph";
    private const string OutputFolder = "Assets/Art/Shared/Meshes/Grass Blend";
    private const string UndoName = "Сглаживание переходов покрытия";
    [Serializable] private class Report { public bool success; public int renderers; public int meshes; public int created; public int updated; public string scene; public string backup; public string error; }

    [MenuItem("Tools/Материалы/Подготовить мягкие переходы покрытия %#&F11")]
    public static void PrepareActiveScene()
    {
        var report = new Report();
        int undoGroup = -1;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Выйдите из режима игры.");
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Сначала сохраните сцену.");
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null) throw new InvalidOperationException("Не найден шейдер покрытия.");
            MeshFilter[] filters = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshFilter>(true))
                .Where(filter => filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0
                    && filter.TryGetComponent<MeshRenderer>(out var renderer)
                    && renderer.sharedMaterials.Any(material => material != null && material.shader == shader && material.IsKeywordEnabled("_GRASS_BLEND_ON"))
                    && !GrassBlendMeshBuilder.HasCoverageNormals(filter.sharedMesh)).ToArray();
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Не удалось сохранить сцену.");
            report.scene = scene.path;
            report.backup = Path.Combine(Path.GetTempPath(), "GrassBlendScene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity");
            File.Copy(Path.GetFullPath(scene.path), report.backup);
            EnsureFolder(OutputFolder);
            var prepared = new Dictionary<Mesh, Mesh>();
            Undo.IncrementCurrentGroup(); undoGroup = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName(UndoName);
            foreach (Mesh source in filters.Select(filter => filter.sharedMesh).Distinct())
            {
                if (AssetDatabase.GetAssetPath(source).StartsWith(OutputFolder + "/", StringComparison.Ordinal))
                {
                    Mesh updated = GrassBlendMeshBuilder.Build(source);
                    updated.name = source.name;
                    Undo.RecordObject(source, UndoName);
                    EditorUtility.CopySerialized(updated, source);
                    EditorUtility.SetDirty(source);
                    UnityEngine.Object.DestroyImmediate(updated);
                    prepared.Add(source, source);
                    report.updated++;
                    continue;
                }
                string name = string.Concat(source.name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                string path = OutputFolder + "/" + name + " " + GrassBlendMeshBuilder.Fingerprint(source).Substring(0, 16) + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    mesh = GrassBlendMeshBuilder.Build(source);
                    AssetDatabase.CreateAsset(mesh, path);
                    report.created++;
                }
                if (mesh.vertexCount != source.vertexCount || mesh.subMeshCount != source.subMeshCount)
                    throw new InvalidOperationException("Подготовленный меш не соответствует исходному: " + source.name);
                prepared.Add(source, mesh);
            }
            foreach (MeshFilter filter in filters)
            {
                Undo.RecordObject(filter, UndoName);
                filter.sharedMesh = prepared[filter.sharedMesh];
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }
            foreach (Mesh mesh in prepared.Values) AssetDatabase.SaveAssetIfDirty(mesh);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Не удалось сохранить подготовленную сцену.");
            Undo.CollapseUndoOperations(undoGroup);
            report.renderers = filters.Length; report.meshes = prepared.Count; report.success = true;
            Debug.Log($"Мягкие переходы покрытия: объектов {report.renderers}, общих мешей {report.meshes}.");
        }
        catch (Exception error)
        {
            if (undoGroup >= 0) Undo.RevertAllDownToGroup(undoGroup);
            report.error = error.ToString(); Debug.LogException(error);
        }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "GrassBlendPreparation.json"), JsonUtility.ToJson(report, true));
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
