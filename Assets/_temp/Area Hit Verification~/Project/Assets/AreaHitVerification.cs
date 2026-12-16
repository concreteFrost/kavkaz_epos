using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor;

public class AreaHitVerification : MonoBehaviour
{
    private const string Root = "Assets/Area Hit Spell/";
    private int assertions;
    private ProjectilePoolManager pool;
    private GameObject prefab;
    private ProbeTarget source;
    private ProbeTarget target;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => new GameObject("Verification").AddComponent<AreaHitVerification>();

    private void Check(bool pass, string text)
    {
        if (!pass) throw new Exception(text);
        assertions++;
    }
    private static void Set(object instance, string field, object value, Type owner = null) =>
        (owner ?? instance.GetType()).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    private DelayedAreaProjectile Active()
    {
        foreach (var p in pool.GetComponentsInChildren<DelayedAreaProjectile>()) if (p.gameObject.activeInHierarchy) return p;
        return null;
    }
    private ProjectileData Data() => new ProjectileData {
        source = source, target = target, damageData = new DamageData { finalDamage = 10 }, moveSO = null, lifetime = 10
    };
    private void Start() => StartCoroutine(Guard(Tests()));
    private IEnumerator Guard(IEnumerator tests)
    {
        while (true)
        {
            bool more;
            try { more = tests.MoveNext(); }
            catch (Exception error) {
                File.WriteAllText("../result.txt", error.ToString());
                Debug.LogException(error); EditorApplication.Exit(1); yield break;
            }
            if (!more) break;
            yield return tests.Current;
        }
        File.WriteAllText("../result.txt", "PASS: " + assertions + " assertions. Real Unity Play Mode physics: PRE timing, stationary sphere, once per target, reuse, source death, ground skip, moving arbitrary target and no-target scatter.");
        EditorApplication.Exit(0);
    }
    private IEnumerator Tests()
    {
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "SkvernaAreaHit_prefab.prefab");
        Check(prefab != null, "Prefab import failed");
        var template = prefab.GetComponent<DelayedAreaProjectile>();
        Check(template != null && prefab.GetComponent<StaticDamageCollider>() != null, "Missing scripts");
        var spell = AssetDatabase.LoadAssetAtPath<SpellProjectileSO>(Root + "test_spell_skverna_area_hit.asset");
        Check(spell != null && spell.prefab == prefab && spell.attackSO is GroundAreaAttackSO, "Spell references failed");
        Check(spell.moveSO == null && spell.speed == 0, "Delayed attack unexpectedly requires movement");
        pool = new GameObject("Pool").AddComponent<ProjectilePoolManager>();
        source = new GameObject("Arbitrary Source").AddComponent<ProbeTarget>();
        source.transform.position = new Vector3(30, 0, 0);
        target = new GameObject("Arbitrary Target").AddComponent<ProbeTarget>();
        target.type = CharacterType.Enemy;
        var targetCollider = target.gameObject.AddComponent<BoxCollider>();
        targetCollider.size = Vector3.one;
        target.transform.position = new Vector3(0, .5f, 0);

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, Data());
        var first = Active(); int firstId = first.GetInstanceID();
        var warning = first.transform.Find("AreaHitWarning_prefab").gameObject;
        var impact = first.transform.Find("SkvernaAreaHitVisual_prefab").gameObject;
        Check(warning.activeSelf && !impact.activeSelf, "PRE state is not exclusive");
        Check(!first.GetComponent<SphereCollider>().enabled, "Damage enabled during PRE");
        yield return new WaitForSeconds(.15f);
        Check(target.hits == 0, "PRE dealt damage");
        yield return new WaitForSeconds(.65f);
        yield return new WaitForFixedUpdate();
        Check(target.hits == 1 && target.damage == 10, "Stationary sphere did not damage target exactly once");
        Check(!warning.activeSelf && impact.activeSelf, "PRE did not end on HIT");
        yield return new WaitForSeconds(.3f);
        Check(!first.GetComponent<SphereCollider>().enabled, "Damage window did not close");
        Check(target.hits == 1, "Trigger stay repeated damage");
        yield return new WaitForSeconds(1.1f);
        Check(Active() == null && !first.gameObject.activeSelf && first.data == null, "Return did not reset pooled instance");

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, Data());
        first = Active();
        Check(first.GetInstanceID() == firstId, "Pool did not reuse the instance");
        target.transform.position = new Vector3(10, .5f, 0);
        yield return new WaitForSeconds(.8f);
        Check(target.hits == 1, "Leaving a fixed PRE did not avoid damage");
        target.transform.position = new Vector3(0, .5f, 0);
        yield return new WaitForSeconds(.06f);
        Check(target.hits == 2, "Entering an active sphere was not detected");
        pool.Return(first.gameObject);

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, Data());
        first = Active();
        source.dead = true;
        yield return null; yield return null;
        Check(Active() == null && !first.GetComponent<SphereCollider>().enabled, "Dead source left an active strike");
        source.dead = false;

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, Data());
        first = Active();
        Set(first, "warningDuration", 1.5f);
        first.Init(Data());
        // Init normally happens inactive. Re-enable the active probe exactly as the real pool does.
        first.gameObject.SetActive(false);
        first.Init(Data());
        first.gameObject.SetActive(true);
        yield return new WaitForSeconds(1.15f);
        Check(warning.activeSelf && first.GetComponent<SphereCollider>().enabled == false, "Long PRE ended early");
        Check(warning.transform.Find("Boundary").GetComponent<ParticleSystem>().particleCount > 0, "Long PRE is active but invisible");
        yield return new WaitForSeconds(.4f);
        Check(!warning.activeSelf && impact.activeSelf, "Long PRE did not switch to HIT");
        pool.ClearPools(); yield return null;
        Check(pool.GetComponentsInChildren<DelayedAreaProjectile>(true).Length == 0, "ClearPools left old attacks");

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground"; ground.transform.position = new Vector3(0, -1, 0);
        ground.transform.localScale = new Vector3(200, 2, 200);
        var attack = ScriptableObject.CreateInstance<GroundAreaAttackSO>();
        var emitter = source.gameObject.AddComponent<ProbeEmitter>();
        emitter.spell = spell; emitter.source = source; emitter.target = target;
        Set(attack, "scatterRadius", 0f);
        target.transform.position = new Vector3(0, .5f, 0);
        Physics.SyncTransforms();
        attack.Execute(emitter, 2, .15f);
        yield return null;
        var fixedPoint = Active();
        Check(fixedPoint != null && Mathf.Abs(fixedPoint.transform.position.x) < .01f, "Target position was not used");
        target.transform.position = new Vector3(8, .5f, 0);
        yield return new WaitForSeconds(.18f);
        var shots = pool.GetComponentsInChildren<DelayedAreaProjectile>();
        Check(shots.Length == 2, "Series did not produce two attacks");
        Check(Mathf.Abs(fixedPoint.transform.position.x) < .01f, "Existing PRE followed target");
        bool followed = false;
        foreach (var shot in shots) if (Mathf.Abs(shot.transform.position.x - 8) < .01f) followed = true;
        Check(followed, "Next strike did not follow an arbitrary moving target");
        pool.ClearPools(); yield return null;

        emitter.target = null; Set(attack, "scatterRadius", 5f);
        attack.Execute(emitter, 6, .01f);
        yield return new WaitForSeconds(.2f);
        shots = pool.GetComponentsInChildren<DelayedAreaProjectile>();
        Check(shots.Length == 6, "No-target cast was rejected");
        foreach (var shot in shots) {
            Vector3 delta = shot.transform.position - source.transform.position;
            Check(new Vector2(delta.x, delta.z).magnitude <= 5.01f, "No-target strike was not around caster");
        }
        pool.ClearPools(); yield return null;
        ground.SetActive(false); Physics.SyncTransforms();
        attack.Execute(emitter, 3, .01f);
        yield return new WaitForSeconds(.15f);
        Check(Active() == null, "Attack spawned with no ground");

        target.dead = true; emitter.target = target;
        ground.SetActive(true); Physics.SyncTransforms();
        attack.Execute(emitter, 1, .1f); yield return null;
        Check(Active() != null && Active().data.target == null, "Dead target did not fall back to chaotic cast");
        pool.ClearPools();
    }
}
