
using System;
using UnityEngine;
namespace UnityEngine {
    public class MonoBehaviour { }
    public struct Vector3 { public float y; public Vector3(float x, float y, float z) { this.y = y; } }
    public class Transform { public Vector3 position; }
}
public enum BalanceDamageType { Extreme }
public class DamageData { public float damageMultiplier, finalDamage, impactForce; public BalanceDamageType balanceDamageType; }
public interface IDamagable { bool IsDead { get; } void TakeDamage(DamageData data); }
public interface IRagdollController { bool IsKnockedOut { get; } bool IsBonesMoving(float threshold = 0.1f); }
public class CharacterAudioManager { public int Steps; public void PlayWalk() { Steps++; } }
public class FakeDamage : IDamagable { public bool IsDead { get; set; } public int Hits; public float Damage; public void TakeDamage(DamageData data) { Hits++; Damage += data.finalDamage; } }
public class FakeRagdoll : IRagdollController { public bool IsKnockedOut { get; set; } public bool Moving; public bool IsBonesMoving(float threshold = 0.1f) => Moving; }
public class Probe : AiFallController { public void Tick() => TrackFall(); }
public static class Program {
    private static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    public static void Main() {
        var fall = new Probe(); var ragdoll = new FakeRagdoll(); var damage = new FakeDamage();
        var body = new Transform(); var audio = new CharacterAudioManager();
        fall.Init(ragdoll, damage, body, audio);
        for (int i = 0; i < 120; i++) fall.Tick();
        Require(audio.Steps == 0, "Standing produced a landing sound");
        body.position = new Vector3(0, 10, 0); ragdoll.IsKnockedOut = true; ragdoll.Moving = true;
        for (int i = 0; i < 120; i++) fall.Tick();
        Require(audio.Steps == 0, "Moving ragdoll produced a landing sound");
        body.position = new Vector3(0, 0, 0); ragdoll.Moving = false;
        for (int i = 0; i < 120; i++) fall.Tick();
        Require(audio.Steps == 1, "Resting ragdoll repeated landing sounds: " + audio.Steps);
        Require(damage.Hits == 1 && damage.Damage == 48, "Fall damage was not applied once at its original amount");
        for (int i = 0; i < 120; i++) { ragdoll.Moving = i % 2 == 0; fall.Tick(); }
        Require(audio.Steps == 1 && damage.Hits == 1, "Ragdoll jitter repeated landing processing");
        ragdoll.IsKnockedOut = false; fall.Tick();
        ragdoll.IsKnockedOut = true; ragdoll.Moving = true; body.position = new Vector3(0, 4, 0); fall.Tick();
        body.position = new Vector3(0, 0, 0); ragdoll.Moving = false;
        for (int i = 0; i < 120; i++) fall.Tick();
        Require(audio.Steps == 2 && damage.Hits == 1, "Second knockout did not reset landing state correctly");
        damage.IsDead = true;
        for (int i = 0; i < 120; i++) fall.Tick();
        Require(audio.Steps == 2, "Dead character produced landing sounds");
        Console.WriteLine("PASS: standing, moving ragdoll, 120 resting frames, jitter, fall damage, second knockout, dead character.");
    }
}
