using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class WolfStrafeClipProbe
{
    public static void Run()
    {
        var lines = new List<string>();
        foreach (string name in new[] {"Wolf@Walk.FBX", "Wolf@WalkTurnL.FBX", "Wolf@WalkTurnR.FBX", "Wolf@RunTurnL.FBX", "Wolf@RunTurnR.FBX", "Wolf@WalkTurnL_RM.FBX", "Wolf@WalkTurnR_RM.FBX"})
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SK_Wolf.FBX"));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = go.GetComponent<Animator>();
            var collector = go.AddComponent<RootMotionCollector>(); collector.animator = animator;
            var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/" + name).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            var controller = new AnimatorController(); controller.AddLayer("Base");
            var state = controller.layers[0].stateMachine.AddState("Move"); state.motion = clip;
            animator.runtimeAnimatorController = controller; animator.applyRootMotion = true; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind(); animator.Update(0f); animator.Play("Move", 0, 0f);
            var bones = go.GetComponentsInChildren<Transform>(); var head = bones.First(t => t.name == "Wolf_ Head"); var pelvis = bones.First(t => t.name == "Wolf_ Pelvis");
            Vector3 delta = Vector3.zero; float yaw = 0, minHeading = float.MaxValue, maxHeading = float.MinValue;
            for (int i = 0; i < 60; i++)
            {
                animator.Update(clip.length / 60f);
                delta += animator.deltaPosition; yaw += Mathf.DeltaAngle(0f, animator.deltaRotation.eulerAngles.y);
                Vector3 forward = head.position - pelvis.position;
                float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                minHeading = Mathf.Min(minHeading, heading); maxHeading = Mathf.Max(maxHeading, heading);
            }
            lines.Add($"{name}: clip={clip.name}; length={clip.length:F3}; delta={delta:F4}; yaw={yaw:F2}; bodyHeading={minHeading:F1}..{maxHeading:F1}");
            Object.DestroyImmediate(go); Object.DestroyImmediate(controller);
        }
        File.WriteAllLines("../StrafeClips.txt", lines);
    }
}
