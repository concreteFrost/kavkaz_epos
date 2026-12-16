using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class VerifyDelayedAudio
{
    private static int assertions;
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); assertions++; }
    private static void Call(object value, string method) => value.GetType().GetMethod(method, Flags).Invoke(value, null);
    private static void Advance(DelayedAreaProjectile shot) {
        typeof(DelayedAreaProjectile).GetField("remainingTime", Flags).SetValue(shot, 0f); Call(shot, "Update");
    }
    private static DelayedAreaProjectile Active(ProjectilePoolManager pool) {
        foreach (var shot in pool.GetComponentsInChildren<DelayedAreaProjectile>()) if (shot.gameObject.activeInHierarchy) return shot;
        return null;
    }
    public static void Run()
    {
        try { Test(); }
        catch (Exception error) { File.WriteAllText("../audio-result.txt", error.ToString()); Debug.LogException(error); EditorApplication.Exit(1); return; }
        File.WriteAllText("../audio-result.txt", "PASS: " + assertions + " audio lifecycle assertions using an instrumented FMOD stand-in: no sound during inactive preparation; PRE=1; HIT=2 at damage activation; no replay on damage-window end; stop/release/detach on pool return, disable, destroy and source death; null audio event; reuse without leaked handles. Actual FMOD sound playback was not tested.");
        EditorApplication.Exit(0);
    }
    private static void Test()
    {
        Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
        var pool = new GameObject("Pool").AddComponent<ProjectilePoolManager>();
        if (ProjectilePoolManager.Instance == null) Call(pool, "Awake");
        var source = new GameObject("Source").AddComponent<ProbeTarget>();
        var prefab = new GameObject("Audio Test Projectile"); prefab.SetActive(false);
        prefab.AddComponent<SphereCollider>(); var collider = prefab.AddComponent<StaticDamageCollider>();
        var template = prefab.AddComponent<DelayedAreaProjectile>();
        typeof(Projectile).GetField("damageCollider", Flags).SetValue(template, collider);
        var data = new ProjectileData { source=source, ev_audio = new FMODUnity.EventReference {hasValue=true} };
        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data);
        var shot = Active(pool); int firstId = shot.GetInstanceID();
        Check(AudioProbe.starts == 0, "Sound started before activation callback");
        Call(shot, "OnEnable");
        Check(AudioProbe.starts == 1 && AudioProbe.lastState == 1f && AudioProbe.active.Count == 1, "PRE audio not started without visuals");
        Check(!shot.GetComponent<SphereCollider>().enabled && AudioProbe.hits == 0, "PRE already played HIT");
        Advance(shot);
        Check(shot.GetComponent<SphereCollider>().enabled && AudioProbe.hits == 1 && AudioProbe.lastState == 2f, "HIT did not coincide with damage activation");
        Advance(shot);
        Check(!shot.GetComponent<SphereCollider>().enabled && AudioProbe.hits == 1, "HIT repeated on damage window end");
        Advance(shot);
        Check(Active(pool) == null && AudioProbe.stops == 1 && AudioProbe.detaches == 1 && AudioProbe.active.Count == 0 && !AudioProbe.lastFade, "Pool return leaked sound");
        shot.ResetForPool();
        Check(AudioProbe.stops == 1, "Repeated reset stopped a released handle again");

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data); shot = Active(pool); Call(shot,"OnEnable");
        Check(shot.GetInstanceID() == firstId && AudioProbe.starts == 2 && AudioProbe.active.Count == 1, "Reuse did not create one fresh sound handle");
        source.dead = true; Call(shot, "Update"); source.dead = false;
        Check(Active(pool) == null && AudioProbe.stops == 2 && AudioProbe.hits == 1 && AudioProbe.active.Count == 0, "Source death did not stop PRE sound");

        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data); shot = Active(pool); Call(shot,"OnEnable");
        typeof(Projectile).GetMethod("OnDisable", Flags).Invoke(shot,null);
        Check(AudioProbe.stops == 3 && AudioProbe.active.Count == 0, "OnDisable leaked sound"); pool.Return(shot.gameObject);
        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data); shot = Active(pool); Call(shot,"OnEnable");
        typeof(Projectile).GetMethod("OnDestroy", Flags).Invoke(shot,null);
        Check(AudioProbe.stops == 4 && AudioProbe.active.Count == 0, "OnDestroy leaked sound"); pool.Return(shot.gameObject);

        data.ev_audio = default;
        pool.SpawnProjectile(prefab, Vector3.zero, Quaternion.identity, data); shot = Active(pool); Call(shot,"OnEnable"); Advance(shot); pool.Return(shot.gameObject);
        Check(AudioProbe.starts == 4 && AudioProbe.stops == 4 && AudioProbe.hits == 1 && AudioProbe.active.Count == 0, "Null audio event produced audio calls");
    }
}
