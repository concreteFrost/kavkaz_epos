using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

public static class RootMotionProbe
{
    public static void Run()
    {
        var lines = new List<string>();
        try
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SK_Wolf.FBX");
            var clip = GetClip("Wolf@JumpBite_RM.FBX");
            lines.Add($"Клип {clip.name}: length={clip.length}, speed={clip.averageSpeed}, rootCurves={clip.hasRootCurves}, motionCurves={clip.hasMotionCurves}");
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                if (binding.path == "" || binding.path == "root")
                    lines.Add($"Кривая {binding.path}: {binding.propertyName}");

            var sources = new List<NavMeshBuildSource>();
            sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.TRS(new Vector3(0, -0.1f, 0), Quaternion.identity, Vector3.one),
                size = new Vector3(100, 0.2f, 100), area = 0 });
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources,
                new Bounds(Vector3.zero, new Vector3(100, 20, 100)), Vector3.zero, Quaternion.identity);
            var nav = NavMesh.AddNavMeshData(data);
            try
            {
                for (int mode = 0; mode < 4; mode++)
                {
                    var go = UnityEngine.Object.Instantiate(model);
                    go.name = "Root Motion Probe";
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var animator = go.GetComponent<Animator>();
                    var collector = go.AddComponent<RootMotionCollector>();
                    collector.animator = animator;
                    RuntimeAnimatorController controller;
                    if (mode == 0)
                    {
                        var simple = new AnimatorController();
                        simple.AddLayer("Base");
                        var state = simple.layers[0].stateMachine.AddState("Attack");
                        state.motion = clip;
                        controller = simple;
                    }
                    else
                    {
                        var layered = new AnimatorOverrideController(AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Controller_Animal.controller"));
                        layered["Idle"] = GetClip("Wolf@IdleBreathe.FBX");
                        layered["Walk"] = GetClip("Wolf@Walk.FBX");
                        layered["Run"] = GetClip("Wolf@Run.FBX");
                        layered["Attack"] = clip;
                        controller = layered;
                    }
                    animator.runtimeAnimatorController = controller;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.applyRootMotion = true;
                    animator.Rebind();
                    animator.Update(0f);
                    if (mode > 0)
                    {
                        animator.SetLayerWeight(1, 1f);
                        if (mode == 3) animator.SetLayerWeight(2, 0f);
                        animator.Play("Attack", 1, 0f);
                    }
                    else animator.Play("Attack", 0, 0f);
                    if (mode >= 2)
                    {
                        collector.agent = go.AddComponent<NavMeshAgent>();
                        collector.agent.updateRotation = false;
                        collector.agent.isStopped = true;
                        lines.Add($"Режим {mode}: onNavMesh={collector.agent.isOnNavMesh}");
                    }
                    collector.delta = Vector3.zero;
                    collector.frames = 0;
                    Vector3 sampledDelta = Vector3.zero;
                    for (int i = 0; i < 48; i++)
                    {
                        animator.Update(1f / 60f);
                        sampledDelta += animator.deltaPosition;
                    }
                    lines.Add($"Режим {mode}: sampledDelta={sampledDelta:F4}");
                    lines.Add($"Режим {mode}: delta={collector.delta:F4}, frames={collector.frames}, transform={go.transform.position:F4}, agent={(collector.agent != null ? collector.agent.nextPosition.ToString("F4") : "нет")}");
                    UnityEngine.Object.DestroyImmediate(go);
                    UnityEngine.Object.DestroyImmediate(controller);
                }
            }
            finally { nav.Remove(); UnityEngine.Object.DestroyImmediate(data); }
        }
        catch (Exception e) { lines.Add(e.ToString()); }
        File.WriteAllLines("../Results.txt", lines);
        foreach (var line in lines) Debug.Log(line);
    }

    private static AnimationClip GetClip(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/" + name).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
}
