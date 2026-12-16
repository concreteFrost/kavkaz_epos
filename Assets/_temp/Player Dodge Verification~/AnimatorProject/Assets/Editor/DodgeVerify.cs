using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class DodgeVerify
{
    public static void Run()
    {
        try
        {
            var report = new StringBuilder();
            foreach (float duration in new[] { 0.25f, 0.1f, 0f })
                RunCase(duration, report);
            File.WriteAllText("../animator-result.txt", report.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            File.WriteAllText("../animator-result.txt", exception.ToString());
            EditorApplication.Exit(1);
        }
    }

    private static void RunCase(float duration, StringBuilder report)
    {
        string suffix = duration.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        var controller = AnimatorController.CreateAnimatorControllerAtPath("Assets/Probe" + suffix + ".controller");
        controller.AddParameter("IsDodging", AnimatorControllerParameterType.Bool);
        controller.AddLayer("Armed Layer");
        controller.AddLayer("Combat Layer");
        controller.AddLayer("Shield Layer");
        controller.AddLayer("Interraction Layer");
        controller.AddLayer("Dodge Layer");
        for (int layer = 0; layer < controller.layers.Length; layer++)
        {
            controller.layers[layer].stateMachine.AddState("New State");
        }
        var layers = controller.layers;
        for (int layer = 0; layer < layers.Length; layer++) layers[layer].defaultWeight = 1;
        controller.layers = layers;
        var combat = controller.layers[2].stateMachine;
        var attack = combat.AddState("Attack_0");
        attack.motion = CreateClip("Attack" + suffix, 0f);
        attack.AddStateMachineBehaviour<HumanoidAttackBehaviour>();
        var exit = attack.AddExitTransition();
        exit.hasExitTime = true;
        exit.exitTime = 0.75f;
        exit.hasFixedDuration = true;
        exit.duration = 0.25f;
        var dodgeMachine = controller.layers[5].stateMachine;
        var empty = dodgeMachine.defaultState;
        var dodge = dodgeMachine.AddState("Dodge Blend Tree");
        dodge.motion = CreateClip("Dodge" + suffix, 1f);
        dodge.AddStateMachineBehaviour<DodgeBehaviour>();
        var transition = empty.AddTransition(dodge);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        transition.AddCondition(AnimatorConditionMode.If, 0f, "IsDodging");
        AssetDatabase.SaveAssets();

        var go = new GameObject("Probe");
        var visual = new GameObject("Visual").transform;
        visual.SetParent(go.transform);
        var body = go.AddComponent<ProbeBody>();
        var animator = go.AddComponent<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.runtimeAnimatorController = controller;
        var player = new PlayerAnimatorController();
        player.Init(animator, null, null, body, body, null, body, body);
        animator.Rebind();
        animator.Update(0f);
        animator.Play("Attack_0", 2, 0f);
        animator.Update(0f);
        for (int step = 0; step < 31; step++) animator.Update(0.02f);
        report.AppendLine($"duration={duration:F2} before: attack={animator.GetCurrentAnimatorStateInfo(2).IsName("Attack_0")}, t={animator.GetCurrentAnimatorStateInfo(2).normalizedTime:F3}, canCancel={body.CanCancelAttack}");
        if (!body.CanCancelAttack) throw new Exception("Окно отмены не открылось на 0.62.");
        body.ForceAttackCancel();
        player.FinishAttackForDodge();
        body.IsDodging = true;
        player.UpdateAnimatorParameters();
        for (int step = 0; step < 16; step++)
        {
            animator.Update(0.02f);
            report.AppendLine($"  +{(step + 1) * 0.02f:F2}s combatEmpty={animator.GetCurrentAnimatorStateInfo(2).IsName("New State")}, dodgeCurrent={animator.GetCurrentAnimatorStateInfo(5).IsName("Dodge Blend Tree")}, transition={animator.IsInTransition(5)}, visualWeight={visual.localPosition.x:F3}, stopMove={body.StopMove}, rootMotion={animator.applyRootMotion}, speed={animator.speed:F2}");
        }
        UnityEngine.Object.DestroyImmediate(go);
    }

    private static AnimationClip CreateClip(string name, float value)
    {
        var clip = new AnimationClip();
        clip.SetCurve("Visual", typeof(Transform), "m_LocalPosition.x", AnimationCurve.Linear(0f, value, 1f, value));
        AssetDatabase.CreateAsset(clip, "Assets/" + name + ".anim");
        return clip;
    }
}
