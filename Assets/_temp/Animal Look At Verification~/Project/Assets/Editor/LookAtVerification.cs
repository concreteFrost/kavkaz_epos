using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class LookAtVerification
{
    [Serializable] private class Node
    {
        public string id, parent, name;
        public Vector3 position, scale;
        public Quaternion rotation;
    }
    [Serializable] private class Skeleton { public Node[] nodes; }
    private class Damage : IDamagable
    {
        public bool IsDead { get; set; }
        public bool IsDamaged { get; set; }
        public bool IsKnockedOut { get; set; }
    }
    private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly List<string> results = new List<string>();
    private static GameObject root, target;
    private static AnimalMotor motor;
    private static AnimalAnimatorLookAt look;
    private static Animator animator;
    private static Transform[] chain;
    private static Vector3 headForward = new Vector3(-0.06698996f, 0.99775375f, 0f);
    private static Damage damage;
    private static Transform Head => chain[chain.Length - 1];
    private static void Set(string field, object value) => typeof(AnimalAnimatorLookAt).GetField(field, Private).SetValue(look, value);
    private static void Tick() => typeof(AnimalAnimatorLookAt).GetMethod("UpdateLook", Private).Invoke(look, new object[] { 1f / 60f });
    private static void Restore() => typeof(AnimalAnimatorLookAt).GetMethod("Update", Private).Invoke(look, null);
    private static void Check(bool condition, string text)
    {
        if (!condition) throw new Exception(text);
        results.Add("PASS: " + text);
    }
    public static void Run()
    {
        int code = 0;
        try
        {
            BuildWolf();
            VerifyClips();
            VerifyLimitsAndLifecycle();
            VerifyAlternativeRig();
        }
        catch (Exception ex) { results.Add("FAIL: " + ex); code = 1; }
        finally
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
            File.WriteAllLines(Path.GetFullPath("../Results.txt"), results);
            EditorApplication.Exit(code);
        }
    }
    private static void BuildWolf()
    {
        var skeleton = JsonUtility.FromJson<Skeleton>(Resources.Load<TextAsset>("skeleton").text);
        var transforms = new Dictionary<string, Transform>();
        foreach (var node in skeleton.nodes) transforms.Add(node.id, new GameObject(node.name).transform);
        foreach (var node in skeleton.nodes)
        {
            Transform t = transforms[node.id];
            if (transforms.TryGetValue(node.parent, out Transform parent)) t.SetParent(parent, false);
            t.localPosition = node.position;
            t.localRotation = node.rotation;
            t.localScale = node.scale;
        }
        root = transforms["2616035828227051155"].gameObject;
        animator = root.AddComponent<Animator>();
        motor = root.AddComponent<AnimalMotor>();
        look = root.AddComponent<AnimalAnimatorLookAt>();
        damage = new Damage();
        target = new GameObject("Target");
        chain = new[] { "3654888728129739268", "2755695661942279395", "495058795841260022", "5037818344331677413" }.Select(id => transforms[id]).ToArray();
        Configure(new[] { 0.2f, 0.2f, 0.2f, 0.4f });
        Check(Vector3.Angle(Head.TransformDirection(headForward), root.transform.forward) < 0.01f, "Wolf head axis matches prefab bind pose");
        motor.SetStrafe(true);
        motor.SetLockTarget(target.transform);
    }
    private static void Configure(float[] weights)
    {
        Type boneType = typeof(AnimalAnimatorLookAt).GetNestedType("LookBone", BindingFlags.NonPublic);
        Array bones = Array.CreateInstance(boneType, chain.Length);
        for (int i = 0; i < chain.Length; i++)
        {
            object entry = Activator.CreateInstance(boneType);
            boneType.GetField("bone").SetValue(entry, chain[i]);
            boneType.GetField("weight").SetValue(entry, weights[i]);
            bones.SetValue(entry, i);
        }
        Set("bones", bones);
        Set("headForward", headForward);
        look.Init(animator, motor, damage);
    }
    private static void VerifyClips()
    {
        foreach (string name in new[] { "Wolf@WalkTurnL", "Wolf@WalkTurnR" })
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/" + name + ".FBX").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            var bindings = AnimationUtility.GetCurveBindings(clip);
            Check(bindings.Any(b => b.path.EndsWith("Wolf_ Head")), name + " contains head animation curves");
            for (int i = 0; i < 300; i++)
            {
                Restore();
                clip.SampleAnimation(root, (i / 60f) % clip.length);
                target.transform.position = Head.position + root.transform.rotation * new Vector3(2f, 0.4f, 5f);
                Tick();
            }
            float error = Vector3.Angle(Head.TransformDirection(headForward), target.transform.position - Head.position);
            results.Add(name + " final gaze error: " + error.ToString("F4") + " degrees");
            Check(error < 3f, name + " gaze overrides animated head direction");
        }
        Restore();
        Quaternion[] original = chain.Select(t => t.localRotation).ToArray();
        for (int i = 0; i < 1000; i++) Tick();
        Restore();
        Check(chain.Select((t, i) => Quaternion.Angle(t.localRotation, original[i]) < 0.05f).All(v => v), "1000 frames without animation evaluation do not accumulate bone rotation");
    }
    private static void VerifyLimitsAndLifecycle()
    {
        Set("maxCorrection", 180f);
        root.transform.rotation = Quaternion.Euler(0f, 93f, 0f);
        for (int i = 0; i < 300; i++)
        {
            Restore();
            target.transform.position = Head.position + root.transform.rotation * new Vector3(10f, 20f, -5f);
            Tick();
        }
        Vector3 direction = root.transform.InverseTransformDirection(Head.TransformDirection(headForward));
        float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float pitch = Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
        Check(Mathf.Abs(yaw - 70f) < 0.5f && Mathf.Abs(pitch - 35f) < 0.5f, "Yaw and pitch limits hold for a rotated animal");
        motor.ResetLockTarget();
        for (int i = 0; i < 300; i++) Tick();
        float currentWeight = (float)typeof(AnimalAnimatorLookAt).GetField("currentWeight", Private).GetValue(look);
        Check(currentWeight < 0.001f, "Losing target smoothly releases gaze");
        motor.SetLockTarget(target.transform);
        damage.IsDead = true;
        Tick();
        Check(!(bool)typeof(AnimalAnimatorLookAt).GetField("poseApplied", Private).GetValue(look), "Death prevents bone correction");
        damage.IsDead = false;
        damage.IsKnockedOut = true;
        Tick();
        Check(!(bool)typeof(AnimalAnimatorLookAt).GetField("poseApplied", Private).GetValue(look), "Knockout prevents bone correction");
        damage.IsKnockedOut = false;
        damage.IsDamaged = true;
        Tick();
        Check(!(bool)typeof(AnimalAnimatorLookAt).GetField("poseApplied", Private).GetValue(look), "Damage prevents bone correction");
        damage.IsDamaged = false;
        motor.StopMove = true;
        for (int i = 0; i < 300; i++) Tick();
        currentWeight = (float)typeof(AnimalAnimatorLookAt).GetField("currentWeight", Private).GetValue(look);
        Check(currentWeight < 0.001f, "Attack movement lock releases gaze");
        motor.StopMove = false;
        motor.SetStrafe(false);
        for (int i = 0; i < 300; i++) Tick();
        currentWeight = (float)typeof(AnimalAnimatorLookAt).GetField("currentWeight", Private).GetValue(look);
        Check(currentWeight < 0.001f, "Strafe-only mode excludes ordinary movement");
        motor.SetStrafe(true);
        for (int i = 0; i < 120; i++) Tick();
        look.enabled = false;
        // В Edit Mode Unity не отправляет OnDisable обычному MonoBehaviour: проверяем обработчик явно.
        typeof(AnimalAnimatorLookAt).GetMethod("OnDisable", Private).Invoke(look, null);
        Check(!(bool)typeof(AnimalAnimatorLookAt).GetField("poseApplied", Private).GetValue(look), "Disabling component restores animation pose");
    }
    private static void VerifyAlternativeRig()
    {
        UnityEngine.Object.DestroyImmediate(root);
        root = new GameObject("OtherAnimal");
        animator = root.AddComponent<Animator>();
        motor = root.AddComponent<AnimalMotor>();
        look = root.AddComponent<AnimalAnimatorLookAt>();
        Transform neck = new GameObject("Neck").transform;
        neck.SetParent(root.transform);
        Transform head = new GameObject("Head").transform;
        head.SetParent(neck);
        head.localPosition = Vector3.up;
        head.localRotation = Quaternion.Euler(0f, 0f, -90f);
        chain = new[] { neck, head };
        headForward = Vector3.right;
        Configure(new[] { 1f, 2f });
        motor.SetStrafe(true);
        motor.SetLockTarget(target.transform);
        for (int i = 0; i < 300; i++)
        {
            Restore();
            target.transform.position = head.position + new Vector3(-2f, 0f, 5f);
            Tick();
        }
        float error = Vector3.Angle(head.TransformDirection(headForward), target.transform.position - head.position);
        results.Add("Alternative rig final gaze error: " + error.ToString("F4") + " degrees");
        Check(error < 1f, "Different two-bone rig and local head axis work without Humanoid avatar");
    }
}
