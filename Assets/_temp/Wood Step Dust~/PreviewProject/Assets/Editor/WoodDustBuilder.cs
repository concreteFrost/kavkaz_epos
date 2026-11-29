using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class WoodDustBuilder
{
    public static void Build()
    {
        try
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            var root = new GameObject("ParticleWoodStepDust_prefab");
            var particle = root.AddComponent<ParticleSystem>();
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particle.main;
            main.duration = 0.12f;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.14f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.72f, 0.66f, 0.56f, 0.2f),
                new Color(0.88f, 0.82f, 0.71f, 0.32f));
            main.gravityModifier = 0f;
            main.maxParticles = 16;
            main.cullingMode = ParticleSystemCullingMode.Automatic;

            var emission = particle.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

            var shape = particle.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 65f;
            shape.radius = 0.09f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var size = particle.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.65f)));

            var color = particle.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f),
                    new GradientAlphaKey(0.6f, 0.35f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            var limit = particle.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0.12f;
            limit.dampen = 0.15f;

            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Shared/Bones Smoke.mat");
            if (renderer.sharedMaterial == null) throw new Exception("Не найден материал дымки.");
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.maxParticleSize = 1f;

            string prefabPath = "Assets/Output/ParticleWoodStepDust_prefab.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            AssetDatabase.SaveAssets();
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (saved == null || saved.GetComponent<ParticleSystem>() == null)
                throw new Exception("Не удалось сохранить префаб.");

            var cameraObject = new GameObject("Preview Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(0.6f, 0.45f, -0.9f);
            camera.transform.LookAt(new Vector3(0f, 0.08f, 0f));
            camera.orthographic = true;
            camera.orthographicSize = 0.36f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.085f, 0.08f, 0.07f);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 10f;

            var boardMaterial = new Material(Shader.Find("Unlit/Color"));
            boardMaterial.color = new Color(0.22f, 0.16f, 0.105f);
            for (int i = 0; i < 5; i++)
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.transform.position = new Vector3((i - 2) * 0.165f, -0.024f, 0f);
                board.transform.localScale = new Vector3(0.155f, 0.04f, 1.5f);
                board.GetComponent<Renderer>().sharedMaterial = boardMaterial;
            }

            const int frameSize = 480;
            var target = new RenderTexture(frameSize, frameSize, 24);
            camera.targetTexture = target;
            var sheet = new Texture2D(frameSize * 4, frameSize, TextureFormat.RGB24, false);
            var frame = new Texture2D(frameSize, frameSize, TextureFormat.RGB24, false);
            var samples = new[] { 0.08f, 0.22f, 0.45f, 0.8f };
            var counts = new int[samples.Length];
            particle.useAutoRandomSeed = false;
            particle.randomSeed = 2187;
            for (int i = 0; i < samples.Length; i++)
            {
                particle.Simulate(samples[i], true, true, true);
                counts[i] = particle.particleCount;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, frameSize, frameSize), 0, 0);
                frame.Apply();
                sheet.SetPixels(i * frameSize, 0, frameSize, frameSize, frame.GetPixels());
            }
            RenderTexture.active = null;
            sheet.Apply();
            File.WriteAllBytes("Assets/Output/preview.png", sheet.EncodeToPNG());
            if (counts[0] != 12 || counts[1] != 12)
                throw new Exception("Неверное число частиц в начале выброса: " + string.Join(",", counts));
            var particles = new ParticleSystem.Particle[16];
            particle.Simulate(0.22f, true, true, true);
            int count = particle.GetParticles(particles);
            for (int i = 0; i < count; i++)
                if (particles[i].position.y < -0.001f)
                    throw new Exception("Пыль направлена вниз.");
            particle.Simulate(1.1f, true, true, true);
            if (particle.particleCount != 0) throw new Exception("Частицы не исчезли: count=" + particle.particleCount);
            File.WriteAllText("Assets/Output/verification.txt",
                "PASS: prefab reload, shared material, single 12-particle burst, upward motion, zero visible particles at 1.1 s.\n" +
                "Samples 0.08 / 0.22 / 0.45 / 0.8 s: " + string.Join(" / ", counts) + "\n" +
                "Preview uses an alpha-blended shader in an isolated built-in-renderer project.\n");
            Debug.Log("WOOD_DUST_BUILD_PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }
}
