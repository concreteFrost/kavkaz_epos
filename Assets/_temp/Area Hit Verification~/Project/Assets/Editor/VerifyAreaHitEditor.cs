using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class VerifyAreaHitEditor
{
    private const string Root = "Assets/Area Hit Spell/";
    private static int assertions;
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Check(bool pass, string message) { if (!pass) throw new Exception(message); assertions++; }
    private static void Set(object value, string field, object data) => value.GetType().GetField(field, Flags).SetValue(value, data);
    private static void Call(object value, string method, params object[] data) => value.GetType().GetMethod(method, Flags).Invoke(value, data);
    private static void Advance(DelayedAreaProjectile value) { Set(value, "remainingTime", 0f); Call(value, "Update"); }
    private static DelayedAreaProjectile Active(ProjectilePoolManager pool) {
        foreach (var p in pool.GetComponentsInChildren<DelayedAreaProjectile>()) if (p.gameObject.activeInHierarchy) return p;
        return null;
    }
    public static void Run()
    {
        try { Test(); }
        catch (Exception error) { File.WriteAllText("../editor-result.txt", error.ToString()); Debug.LogException(error); EditorApplication.Exit(1); return; }
        File.WriteAllText("../editor-result.txt", "PASS: " + assertions + " editor assertions. Imported actual prefab and SO references; stage transitions, no damage before HIT, trigger handlers once per target, pool reuse/reset, configurable PRE particles, source death, target tracking, no-target fallback, no-ground skip and steep-ground rejection. Frame timing and automatic physics callbacks still need Play Mode (blocked by Unity license).");
        EditorApplication.Exit(0);
    }
    private static void Test()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "SkvernaAreaHit_prefab.prefab");
        Check(prefab != null, "Prefab failed to import");
        Check(prefab.GetComponent<DelayedAreaProjectile>() != null && prefab.GetComponent<StaticDamageCollider>() != null, "Missing component scripts");
        foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true)) Check(component != null, "Missing MonoBehaviour");
        Check(prefab.GetComponent<Rigidbody>().isKinematic && !prefab.GetComponent<Rigidbody>().useGravity, "Invalid stationary trigger Rigidbody");
        Check(!prefab.GetComponent<SphereCollider>().enabled && prefab.GetComponent<SphereCollider>().radius == 2f, "Invalid initial sphere");
        var spell = AssetDatabase.LoadAssetAtPath<SpellProjectileSO>(Root + "test_spell_skverna_area_hit.asset");
        Check(spell != null && spell.prefab == prefab && spell.attackSO is GroundAreaAttackSO, "Spell prefab/attack reference failed");
        Check(spell.moveSO == null && spell.speed == 0, "Unexpected movement dependency");
        var pool = new GameObject("Pool").AddComponent<ProjectilePoolManager>();
        if (ProjectilePoolManager.Instance == null) Call(pool, "Awake");
        var source = new GameObject("Arbitrary Caster").AddComponent<ProbeTarget>();
        source.transform.position = new Vector3(30, 0, 0);
        var target = new GameObject("Arbitrary Target").AddComponent<ProbeTarget>();
        target.type = CharacterType.Enemy;
        var collider = target.gameObject.AddComponent<BoxCollider>();
        target.transform.position = new Vector3(0, .5f, 0);
        var data = new ProjectileData { source = source, target = target, damageData = new DamageData { finalDamage = 10 } };
        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data);
        var shot = Active(pool); var id = shot.GetInstanceID();
        Call(shot, "OnEnable");
        var warning = shot.transform.Find("AreaHitWarning_prefab").gameObject;
        var impact = shot.transform.Find("SkvernaAreaHitVisual_prefab").gameObject;
        var sphere = shot.GetComponent<SphereCollider>();
        var damage = shot.GetComponent<StaticDamageCollider>();
        Check(warning.activeSelf && !impact.activeSelf && !sphere.enabled, "Incorrect PRE state");
        Call(damage, "OnTriggerStay", collider);
        Check(target.hits == 0, "PRE dealt damage");
        Advance(shot);
        Check(!warning.activeSelf && impact.activeSelf && sphere.enabled, "Incorrect HIT state");
        Physics.SyncTransforms();
        Check(Array.IndexOf(Physics.OverlapSphere(Vector3.zero, 2f), collider) >= 0, "Target not geometrically inside sphere");
        Call(damage, "OnTriggerEnter", collider); Call(damage, "OnTriggerStay", collider);
        Check(target.hits == 1 && target.damage == 10, "Repeated trigger callback dealt repeated damage");
        var secondCollider = target.gameObject.AddComponent<SphereCollider>();
        Call(damage, "OnTriggerEnter", secondCollider);
        Check(target.hits == 1, "Two colliders of one target dealt repeated damage");
        Advance(shot);
        Check(!sphere.enabled, "Damage did not end");
        Call(damage, "OnTriggerStay", collider);
        Check(target.hits == 1, "Recovery dealt damage");
        Advance(shot);
        Check(Active(pool) == null && shot.data == null && !warning.activeSelf && !impact.activeSelf, "Pool reset failed");

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data); shot = Active(pool); Call(shot, "OnEnable");
        Check(shot.GetInstanceID() == id, "Pool failed to reuse instance");
        Advance(shot); Call(damage, "OnTriggerStay", collider);
        Check(target.hits == 2, "Reuse retained hit targets");
        pool.Return(shot.gameObject);
        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data); shot = Active(pool); Call(shot, "OnEnable");
        source.dead = true; Call(shot, "Update");
        Check(Active(pool) == null && !sphere.enabled, "Dead source failed to cancel pending hit"); source.dead = false;

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data); shot = Active(pool);
        Set(shot, "warningDuration", 2f); shot.Init(data); Call(shot, "OnEnable");
        foreach (var particles in warning.GetComponentsInChildren<ParticleSystem>()) {
            Check(Mathf.Abs(particles.main.simulationSpeed - .375f) < .001f, "PRE animation did not adapt to delay");
        }
        var boundary = warning.transform.Find("Boundary").GetComponent<ParticleSystem>();
        boundary.Simulate(3f, true, true, false);
        Check(boundary.main.loop && !boundary.colorOverLifetime.enabled && boundary.particleCount > 0, "PRE border does not persist until HIT");
        Check(warning.activeSelf && !sphere.enabled, "Long PRE ended without HIT");
        Advance(shot); Check(!warning.activeSelf && sphere.enabled, "Long PRE failed to end at HIT");
        pool.Return(shot.gameObject);
        Set(shot, "warningDuration", .75f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground"; ground.transform.position = new Vector3(0, -1, 0); ground.transform.localScale = new Vector3(200, 2, 200);
        var attack = ScriptableObject.CreateInstance<GroundAreaAttackSO>(); Set(attack, "scatterRadius", 0f);
        var emitter = source.gameObject.AddComponent<ProbeEmitter>(); emitter.source = source; emitter.spell = spell; emitter.target = target;
        target.transform.position = new Vector3(0, .5f, 0); Physics.SyncTransforms();
        var routine = (IEnumerator)typeof(GroundAreaAttackSO).GetMethod("SpawnRoutine", Flags).Invoke(attack, new object[] { emitter, 2, 2.5f });
        Check(routine.MoveNext(), "First series iteration missing");
        var first = Active(pool); Check(first != null && first.transform.position.x == 0f, "First strike missed target center");
        target.transform.position = new Vector3(8, .5f, 0); Physics.SyncTransforms();
        Check(!routine.MoveNext(), "Two-shot series did not finish");
        bool followed = false;
        foreach (var active in pool.GetComponentsInChildren<DelayedAreaProjectile>()) if (Mathf.Abs(active.transform.position.x - 8) < .001f) followed = true;
        Check(followed && first.transform.position.x == 0, "Next strike failed to track target or existing PRE moved");
        foreach (var active in pool.GetComponentsInChildren<DelayedAreaProjectile>()) pool.Return(active.gameObject);

        Set(attack, "scatterRadius", 5f); emitter.target = null;
        routine = (IEnumerator)typeof(GroundAreaAttackSO).GetMethod("SpawnRoutine", Flags).Invoke(attack, new object[] { emitter, 12, 2.5f });
        while (routine.MoveNext()) { }
        var shots = pool.GetComponentsInChildren<DelayedAreaProjectile>(); Check(shots.Length == 12, "No-target cast rejected");
        foreach (var active in shots) {
            var offset = active.transform.position - source.transform.position;
            Check(new Vector2(offset.x, offset.z).magnitude <= 5.001f && active.data.target == null, "Invalid no-target scatter");
            pool.Return(active.gameObject);
        }
        ground.SetActive(false); Physics.SyncTransforms();
        routine = (IEnumerator)typeof(GroundAreaAttackSO).GetMethod("SpawnRoutine", Flags).Invoke(attack, new object[] { emitter, 3, 2.5f });
        while (routine.MoveNext()) { }
        Check(Active(pool) == null, "Spawned without ground instead of skipping");
        ground.SetActive(true); Physics.SyncTransforms();
        emitter.target = target; target.dead = true;
        routine = (IEnumerator)typeof(GroundAreaAttackSO).GetMethod("SpawnRoutine", Flags).Invoke(attack, new object[] { emitter, 1, 2.5f }); routine.MoveNext();
        Check(Active(pool) != null && Active(pool).data.target == null, "Dead target did not use caster fallback");
        foreach (var active in pool.GetComponentsInChildren<DelayedAreaProjectile>()) pool.Return(active.gameObject);
        Set(attack, "minGroundNormalY", 1f); ground.transform.rotation = Quaternion.Euler(0, 0, 30); Physics.SyncTransforms();
        routine = (IEnumerator)typeof(GroundAreaAttackSO).GetMethod("SpawnRoutine", Flags).Invoke(attack, new object[] { emitter, 1, 2.5f }); routine.MoveNext();
        Check(Active(pool) == null, "Spawned on rejected steep slope");
        Check(Active(pool) == null, "Returned attacks became active again");
        assertions += ColliderHierarchyVerification.Test();
    }
}
