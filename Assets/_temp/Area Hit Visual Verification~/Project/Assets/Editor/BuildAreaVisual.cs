using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildAreaVisual
{
    const string Output = "Assets/Output/";
    static readonly Color Purple = new Color(.48f, .08f, .65f, 1f);
    static readonly Color Bright = new Color(.9f, .25f, 1f, 1f);

    public static void Run()
    {
        try
        {
            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            var ring = Ring();
            AssetDatabase.CreateAsset(ring, Output + "Area Hit Ring.asset");
            var flat = Material("Skverna Area Ring", null);
            var soft = Material("Skverna Area Glow", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Shared/Flare20.png"));
            var warning = new GameObject("AreaHitWarning_prefab");
            var border = Particle(warning, "Boundary", flat, .75f, .75f, 4f, Purple, 1);
            border.transform.localPosition = Vector3.up * .04f;
            MeshParticle(border, ring);
            var pulse = Particle(warning, "Closing Ring", flat, .75f, .75f, 4f, Bright, 1);
            pulse.transform.localPosition = Vector3.up * .055f;
            MeshParticle(pulse, ring);
            var size = pulse.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, .04f));
            Save(warning, "AreaHitWarning_prefab");

            var impact = new GameObject("SkvernaAreaHitVisual_prefab");
            var fall = Particle(impact, "Descending Skverna", soft, .2f, .2f, .7f, Bright, 9);
            fall.transform.localPosition = Vector3.up * 5f;
            var shape = fall.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .65f;
            fall.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var main = fall.main; main.startSpeed = 25f;
            var renderer = fall.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.lengthScale = 2f; renderer.velocityScale = .025f;
            var flash = Particle(impact, "Ground Flash", soft, .3f, .3f, 3.8f, Bright, 1);
            flash.transform.localPosition = Vector3.up * .15f;
            var shock = Particle(impact, "Ground Ring", flat, .55f, .55f, 4f, Purple, 1);
            shock.transform.localPosition = Vector3.up * .06f; MeshParticle(shock, ring);
            var grow = shock.sizeOverLifetime; grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .1f, 1, 1));
            var embers = Particle(impact, "Corruption Fragments", soft, .85f, .85f, .2f, Purple, 16);
            embers.transform.localPosition = Vector3.up * .1f;
            var em = embers.main; em.startSpeed = new ParticleSystem.MinMaxCurve(.7f, 2f); em.gravityModifier = .15f;
            var es = embers.shape; es.enabled = true; es.shapeType = ParticleSystemShapeType.Hemisphere; es.radius = .8f;
            Save(impact, "SkvernaAreaHitVisual_prefab");
            AssetDatabase.SaveAssets();
            File.WriteAllText("../result.txt", "PASS: Prefabs saved; warning radius 2m, 0.75s; descending particles 5m/25m/s; impact max lifetime .85s; no loop, no destroy, no runtime scripts.\n");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText("../result.txt", e.ToString()); EditorApplication.Exit(1); }
    }
    static Material Material(string name, Texture texture)
    {
        var m = new Material(Shader.Find("Particles/Standard Unlit")) { name = name, renderQueue = 3000 };
        m.SetFloat("_Mode", 2); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.SetInt("_Cull", 0); m.SetColor("_Color", Color.white);
        m.SetColor("_BaseColor", Color.white); m.SetTexture("_MainTex", texture); m.SetTexture("_BaseMap", texture);
        m.EnableKeyword("_ALPHABLEND_ON");
        AssetDatabase.CreateAsset(m, Output + name + ".mat"); return m;
    }
    static ParticleSystem Particle(GameObject parent, string name, Material material, float duration, float life, float size, Color color, short count)
    {
        var go = new GameObject(name); go.transform.SetParent(parent.transform, false);
        var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = p.main; m.duration = duration; m.loop = false; m.playOnAwake = true; m.startLifetime = life;
        m.startSpeed = 0; m.startSize = size; m.startColor = color; m.maxParticles = 32;
        m.stopAction = ParticleSystemStopAction.None; m.simulationSpace = ParticleSystemSimulationSpace.Local;
        var e = p.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, count) });
        var s = p.shape; s.enabled = false;
        var c = p.colorOverLifetime; c.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .55f), new GradientAlphaKey(0, 1) }); c.color = g;
        var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return p;
    }
    static void MeshParticle(ParticleSystem p, Mesh mesh)
    {
        var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = mesh;
        r.alignment = ParticleSystemRenderSpace.Local;
    }
    static Mesh Ring()
    {
        const int segments = 48; var v = new Vector3[segments * 2]; var uv = new Vector2[v.Length]; var t = new int[segments * 6];
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2 / segments; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            v[i * 2] = d * .5f; v[i * 2 + 1] = d * .475f;
            int n = (i + 1) % segments; int j = i * 6;
            t[j] = i * 2; t[j + 1] = n * 2; t[j + 2] = i * 2 + 1;
            t[j + 3] = n * 2; t[j + 4] = n * 2 + 1; t[j + 5] = i * 2 + 1;
        }
        var m = new Mesh { name = "Area Hit Ring", vertices = v, uv = uv, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    static void Save(GameObject root, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Output + name + ".prefab");
        if (prefab == null || prefab.GetComponentsInChildren<ParticleSystem>().Length == 0) throw new Exception("Missing prefab particles");
        foreach (var p in prefab.GetComponentsInChildren<ParticleSystem>()) if (p.main.loop || p.main.stopAction != ParticleSystemStopAction.None) throw new Exception("Invalid pooled effect");
        UnityEngine.Object.DestroyImmediate(root);
    }
}
