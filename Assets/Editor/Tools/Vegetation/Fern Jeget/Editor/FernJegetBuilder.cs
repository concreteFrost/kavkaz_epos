using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Сборка сохранённых мешей папоротника выполняется только в редакторе.
public static class FernJegetBuilder
{
    private const string Folder = "Assets/Editor/Tools/Vegetation/Fern Jeget";
    private const string BiomeFolder = "Assets/Art/Biomes/Aneli Jeget";
    private const string PrefabPath = BiomeFolder + "/Prefabs/Vegetation/Fern01Jeget_prefab.prefab";
    private const string RequestPath = Folder + "/Working~/build.request";

    [Serializable] private class Frond
    {
        public float yaw, length, reach, rise, droop, roll;
    }

    [Serializable] private class Detail
    {
        public int segments;
        public float screenHeight;
        public int[] fronds;
    }

    [Serializable] private class Settings
    {
        public string sourceMaterial, texture;
        public float widthToLength, fold, windStrength, alphaClip, normalBlend;
        public Frond[] fronds;
        public Detail[] lods;
    }

    [InitializeOnLoadMethod]
    private static void CheckRequest()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(RequestPath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestPath);
            try { Build(); }
            catch (Exception error)
            {
                File.WriteAllText(Folder + "/Working~/failure.txt", error.ToString());
                Debug.LogException(error);
            }
        };
    }

    [MenuItem("Tools/Vegetation/Rebuild Jeget Fern")]
    public static void Build()
    {
        var settings = JsonUtility.FromJson<Settings>(File.ReadAllText(Folder + "/fern_build_settings.json"));
        var importer = (TextureImporter)AssetImporter.GetAtPath(settings.texture);
        if (importer == null) throw new InvalidOperationException("Не найдена текстура папоротника.");
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.mipMapsPreserveCoverage = true;
        importer.alphaTestReferenceValue = settings.alphaClip;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 512;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(settings.texture);
        var source = AssetDatabase.LoadAssetAtPath<Material>(settings.sourceMaterial);
        if (!source || !source.shader.isSupported) throw new InvalidOperationException("Недоступен шейдер растительности.");
        var material = new Material(source) { name = "Fern 01 Jeget", enableInstancing = true };
        foreach (var property in new[] { "_Basemap", "_BaseMap", "_BaseColorMap", "_MainTex" })
            if (material.HasProperty(property)) material.SetTexture(property, texture);
        material.SetColor("_Color", Color.white);
        material.SetFloat("_Wind_Strength", settings.windStrength);
        material.SetFloat("_Alpha_Clip", settings.alphaClip);
        material.SetFloat("_Upward_Normal_Blend", settings.normalBlend);
        material = SaveAsset(material, BiomeFolder + "/Materials/Vegetation/Fern 01 Jeget.mat");

        var root = new GameObject("Fern01Jeget_prefab");
        // Временный объект скрыт от сохранения в открытой сцене.
        root.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            var lods = new LOD[settings.lods.Length];
            var meshes = new List<Mesh>();
            for (var i = 0; i < lods.Length; i++)
            {
                var mesh = CreateMesh(settings, settings.lods[i], i);
                mesh = SaveAsset(mesh, BiomeFolder + "/Models/Vegetation/fern_jeget_lod" + i + ".asset");
                meshes.Add(mesh);
                var child = new GameObject("Fern_LOD" + i, typeof(MeshFilter), typeof(MeshRenderer));
                child.transform.SetParent(root.transform, false);
                child.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                lods[i] = new LOD(settings.lods[i].screenHeight, new Renderer[] { renderer });
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            root.hideFlags = HideFlags.None;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Verify(prefab, texture, settings);
            RenderPreview(meshes[0], material);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static T SaveAsset<T>(T generated, string path) where T : UnityEngine.Object
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!existing) { AssetDatabase.CreateAsset(generated, path); return generated; }
        EditorUtility.CopySerialized(generated, existing);
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(generated);
        return existing;
    }

    private static Mesh CreateMesh(Settings settings, Detail detail, int level)
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        foreach (var index in detail.fronds)
        {
            var frond = settings.fronds[index];
            var rotation = Quaternion.Euler(0, frond.yaw, 0);
            var roll = Quaternion.AngleAxis(frond.roll, Vector3.forward);
            var start = vertices.Count;
            for (var row = 0; row <= detail.segments; row++)
            {
                var t = (float)row / detail.segments;
                var center = new Vector3(0, frond.length * (frond.rise * t - frond.droop * t * t), frond.reach * t * t);
                for (var column = 0; column < 3; column++)
                {
                    var u = column * 0.5f;
                    var offset = new Vector3((u - 0.5f) * settings.widthToLength * frond.length,
                        column == 1 ? settings.fold * Mathf.Sin(Mathf.PI * t) : 0, 0);
                    vertices.Add(rotation * (center + roll * offset));
                    uv.Add(new Vector2(u, t));
                }
                if (row == detail.segments) continue;
                for (var column = 0; column < 2; column++)
                {
                    var a = start + row * 3 + column;
                    triangles.AddRange(new[] { a, a + 3, a + 1, a + 1, a + 3, a + 4 });
                }
            }
        }
        var mesh = new Mesh { name = "FernJeget_LOD" + level };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        // Запас границ учитывает смещение вершин существующим шейдером ветра.
        var bounds = mesh.bounds;
        bounds.Expand(settings.windStrength * 2);
        mesh.bounds = bounds;
        return mesh;
    }

    private static void Verify(GameObject prefab, Texture2D texture, Settings settings)
    {
        if (!prefab || texture.width > 512 || texture.height > 512) throw new InvalidOperationException("Ошибка размера текстуры или префаба.");
        if (prefab.GetComponentsInChildren<MonoBehaviour>(true).Length != 0) throw new InvalidOperationException("В префабе обнаружены скрипты.");
        if (prefab.GetComponentsInChildren<Collider>(true).Length != 0) throw new InvalidOperationException("В префабе обнаружены коллайдеры.");
        var lods = prefab.GetComponent<LODGroup>().GetLODs();
        if (lods.Length != settings.lods.Length) throw new InvalidOperationException("Ошибка LOD.");
        var report = new List<string> { "Проверено загрузкой сохранённого префаба через Unity AssetDatabase.", "Текстура: " + texture.width + " × " + texture.height, "Положение корня: " + prefab.transform.position, "Скриптов и коллайдеров: 0" };
        for (var i = 0; i < lods.Length; i++)
        {
            var renderer = lods[i].renderers.Single();
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            if (!mesh || !renderer.sharedMaterial || renderer.sharedMaterial.GetTexture("_Basemap") != texture) throw new InvalidOperationException("Нарушены ссылки ассетов.");
            if (mesh.triangles.Length / 3 != settings.lods[i].fronds.Length * settings.lods[i].segments * 4) throw new InvalidOperationException("Ошибка геометрии.");
            if (mesh.vertices.Any(v => !float.IsFinite(v.x) || !float.IsFinite(v.y) || !float.IsFinite(v.z))) throw new InvalidOperationException("Ошибка координат.");
            report.Add("LOD" + i + ": " + mesh.vertexCount + " вершин, " + mesh.triangles.Length / 3 + " треугольников; переход " + lods[i].screenRelativeTransitionHeight);
        }
        File.WriteAllLines(Folder + "/Working~/verification.txt", report);
    }

    private static void RenderPreview(Mesh mesh, Material material)
    {
        var preview = new PreviewRenderUtility();
        var still = new Material(material);
        try
        {
            still.SetFloat("_Wind_Strength", 0);
            preview.camera.transform.position = new Vector3(1.25f, 1.1f, 1.5f);
            preview.camera.transform.LookAt(new Vector3(0, 0.32f, 0));
            preview.camera.nearClipPlane = 0.01f;
            preview.camera.farClipPlane = 10;
            preview.camera.orthographic = true;
            preview.camera.orthographicSize = 0.78f;
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = new Color(0.14f, 0.15f, 0.13f, 1);
            preview.lights[0].intensity = 1.15f;
            preview.lights[0].transform.rotation = Quaternion.Euler(45, 35, 0);
            preview.lights[1].intensity = 0.65f;
            preview.ambientColor = new Color(0.5f, 0.5f, 0.5f);
            preview.BeginStaticPreview(new Rect(0, 0, 900, 700));
            preview.DrawMesh(mesh, Matrix4x4.identity, still, 0);
            preview.Render(true);
            var image = preview.EndStaticPreview();
            File.WriteAllBytes(Folder + "/Working~/fern_preview.png", image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        finally { preview.Cleanup(); UnityEngine.Object.DestroyImmediate(still); }
    }
}
