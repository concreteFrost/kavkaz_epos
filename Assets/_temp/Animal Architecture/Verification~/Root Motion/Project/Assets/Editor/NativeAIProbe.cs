using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class NativeAIProbe
{
    private static int checks;
    private static void Check(bool value, string name)
    {
        if (!value) throw new Exception(name);
        checks++;
    }
    public static void Run()
    {
        try
        {
            Attack(false, false); Attack(true, false); Attack(false, true); Attack(true, true);
            SerializedStates();
            File.WriteAllText("../NativeAIResults.txt", "PASS: " + checks + " native Animator lifecycle and prefab serialization assertions.");
        }
        catch (Exception e)
        {
            File.WriteAllText("../NativeAIResults.txt", e.ToString());
            throw;
        }
    }

    private static void Attack(bool animal, bool interrupt)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SK_Wolf.FBX");
        var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Wolf@JumpBite_RM.FBX").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        var go = UnityEngine.Object.Instantiate(source);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var actor = go.AddComponent<NativeActor>();
        var animator = go.GetComponent<Animator>(); actor.animator = animator;
        go.AddComponent<NativeLayer>();
        actor.attack = new WeaponAttack(); actor.IsAttacking = true;
        var controller = new AnimatorController();
        controller.AddLayer("Locomotion"); controller.AddLayer("Combat"); controller.AddLayer("Damage");
        var layers = controller.layers;
        layers[1].defaultWeight = 1; layers[2].defaultWeight = 0; controller.layers = layers;
        var empty = layers[1].stateMachine.AddState("Empty");
        var attack = layers[1].stateMachine.AddState("Attack"); attack.motion = clip;
        if (animal) attack.AddStateMachineBehaviour<AnimalAttackBehaviour>();
        else attack.AddStateMachineBehaviour<HumanoidAttackBehaviour>();
        layers[1].stateMachine.defaultState = empty;
        var exit = attack.AddTransition(empty); exit.hasExitTime = true; exit.exitTime = 1; exit.duration = 0.08f; exit.hasFixedDuration = true;
        animator.runtimeAnimatorController = controller; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Rebind(); animator.Update(0);
        animator.Play("Attack", 1, 0);
        for (int frame = 0; frame < 75; frame++)
        {
            if (interrupt && frame == 5) actor.IsDamaged = true;
            animator.Update(1f / 60f);
        }
        Check(actor.spent == 1, "Stamina must be spent once at animation entry");
        Check(!actor.StopMove && !actor.BlockRotation && !actor.activeMotion && !animator.applyRootMotion, "Animation exit must release motor and root motion");
        Check(animator.GetLayerWeight(1) == 0, "Animation exit must release combat layer");
        if (interrupt)
        {
            Check(actor.cancelled > 0 && actor.ended == 0 && actor.hits == 0, "Interrupted animation must cancel before hit and never complete the combo");
        }
        else
        {
            Check(actor.hits == 1 && actor.ended == 1 && actor.sounds == 1, "Attack, audio and completion must fire exactly once");
            Check(actor.delta.z > 1f, "Native JumpBite root displacement must reach movement callback");
        }
        UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(controller);
    }

    private static void SerializedStates()
    {
        var go = new GameObject("Serialized AI");
        var idle = go.AddComponent<AnimalEnemyIdleState>();
        var patrol = go.AddComponent<EnemyPatrolState>();
        var brain = go.AddComponent<NativeBrain>(); brain.idle = idle; brain.patrol = patrol;
        var serialized = new SerializedObject(patrol);
        var attempts = serialized.FindProperty("maxDestinationAttempts");
        Check(attempts != null && attempts.intValue == 10, "Unity must serialize inherited generic state fields");
        attempts.intValue = 4; serialized.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(go, "Assets/SerializedAI.prefab"); UnityEngine.Object.DestroyImmediate(go);
        var loaded = PrefabUtility.LoadPrefabContents("Assets/SerializedAI.prefab");
        var loadedBrain = loaded.GetComponent<NativeBrain>();
        Check(loadedBrain.idle is AnimalEnemyIdleState && loadedBrain.patrol is EnemyPatrolState, "State references must survive prefab save/load");
        Check(new SerializedObject(loadedBrain.patrol).FindProperty("maxDestinationAttempts").intValue == 4, "Inherited Inspector value must survive prefab save/load");
        PrefabUtility.UnloadPrefabContents(loaded);
    }
}
