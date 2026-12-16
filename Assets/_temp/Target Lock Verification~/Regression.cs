using System;
using System.Reflection;

namespace UnityEngine
{
    public class MonoBehaviour { }
    public class Transform { public Vector3 position; }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static float Distance(Vector3 a, Vector3 b) => MathF.Sqrt(
            (a.x-b.x)*(a.x-b.x) + (a.y-b.y)*(a.y-b.y) + (a.z-b.z)*(a.z-b.z));
    }
    public class Collider
    {
        public IDamagable Target;
        public T GetComponent<T>() where T : class => Target as T;
        public T GetComponentInChildren<T>() where T : class => null;
        public T GetComponentInParent<T>() where T : class => null;
    }
    public static class Physics
    {
        public static Collider[] Candidates = Array.Empty<Collider>();
        public static int Queries;
        public static Collider[] OverlapSphere(Vector3 center, float radius) { Queries++; return Candidates; }
    }
    public static class Mathf { public static float Abs(float x) => MathF.Abs(x); }
    public class Camera
    {
        public static Camera main = new Camera();
        public Vector3 WorldToScreenPoint(Vector3 p) => p;
    }
}
namespace UnityEngine.UI { }
namespace UnityEngine.SceneManagement
{
    public struct Scene { }
    public enum LoadSceneMode { Single }
    public static class SceneManager { public static event Action<Scene, LoadSceneMode> sceneLoaded; }
}
public interface IDamagable
{
    bool IsDead { get; set; }
    bool IsKnockedOut { get; set; }
    CharacterType CharacterType { get; set; }
    UnityEngine.Transform GetOrigin();
    UnityEngine.Transform GetAimTransform();
}
public class PlayerLocomotionActionHandler
{
    public UnityEngine.Transform transform = new UnityEngine.Transform();
    public UnityEngine.Transform Target;
    public bool Strafing;
    public void SetLockTarget(UnityEngine.Transform t) => Target = t;
    public void ResetLockTarget() => Target = null;
    public void SetStrafe(bool enabled) => Strafing = enabled;
}
public class TargetsHealthTracker
{
    public IDamagable LastTarget;
    public void TryAddTarget(IDamagable target) => LastTarget = target;
}
public class Target : IDamagable
{
    public bool IsDead { get; set; }
    public bool IsKnockedOut { get; set; }
    public CharacterType CharacterType { get; set; } = CharacterType.Enemy;
    readonly UnityEngine.Transform origin;
    public Target(float x) { origin = new UnityEngine.Transform { position = new UnityEngine.Vector3(x, 0, 1) }; }
    public UnityEngine.Transform GetOrigin() => origin;
    public UnityEngine.Transform GetAimTransform() => origin;
}
public static class Program
{
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static readonly MethodInfo Update = typeof(PlayerTargetLock).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
    static void Tick(PlayerTargetLock locker) => Update.Invoke(locker, null);
    static void Candidates(params Target[] targets)
    {
        UnityEngine.Physics.Candidates = Array.ConvertAll(targets, t => new UnityEngine.Collider { Target = t });
        UnityEngine.Physics.Queries = 0;
    }
    public static void Main()
    {
        var motion = new PlayerLocomotionActionHandler();
        var health = new TargetsHealthTracker();
        var player = new Target(0) { CharacterType = CharacterType.Player };
        var locker = new PlayerTargetLock();
        locker.Init(motion, player, health);
        int setEvents = 0, resetEvents = 0;
        UnityEngine.Transform eventTarget = null;
        locker.TargetSet += t => { setEvents++; eventTarget = t; };
        locker.TargetReset += () => resetEvents++;

        var dead = new Target(1);
        var near = new Target(3);
        var far = new Target(6);
        var knockedOut = new Target(2) { IsKnockedOut = true };
        var friendly = new Target(0) { CharacterType = CharacterType.FriendlyNPC };
        var prop = new Target(0) { CharacterType = CharacterType.Object };
        locker.SetLockedTarget(dead);
        dead.IsDead = true;
        Candidates(dead, far, friendly, knockedOut, prop, player, near, near);
        int before = setEvents;
        Tick(locker);
        Require(locker.CurrentTarget() == near && motion.Target == near.GetAimTransform(), "Death did not select nearest live enemy");
        Require(motion.Strafing && health.LastTarget == near && eventTarget == near.GetAimTransform(), "Lock consumers not updated");
        Require(setEvents == before + 1 && resetEvents == 0 && UnityEngine.Physics.Queries == 1, "Retarget should use one search without reset");

        Candidates(near, far);
        near.IsKnockedOut = true;
        Tick(locker);
        Require(locker.CurrentTarget() == far && motion.Strafing, "Knockout did not select next live enemy");
        Candidates(far, dead, knockedOut, friendly, prop, new Target(11));
        far.IsDead = true;
        Tick(locker);
        Require(locker.CurrentTarget() == null && motion.Target == null && !motion.Strafing && resetEvents == 1, "No eligible enemy should release lock");
        Candidates(new Target(4));
        Tick(locker);
        Require(UnityEngine.Physics.Queries == 0 && locker.CurrentTarget() == null, "Released lock should not keep searching");

        var active = new Target(4);
        locker.SetLockedTarget(active);
        Candidates(new Target(2));
        Tick(locker);
        Require(locker.CurrentTarget() == active && UnityEngine.Physics.Queries == 0, "Live target should stay locked without extra queries");
        locker.HandleSetTarget();
        Require(locker.CurrentTarget() == null && !motion.Strafing, "Manual unlock failed after automatic target setup");

        locker.SetLockedTarget(active);
        player.IsDead = true;
        Candidates(new Target(2));
        Tick(locker);
        Require(locker.CurrentTarget() == null && UnityEngine.Physics.Queries == 0, "Player death should release lock without retargeting");
        player.IsDead = false;
        var distant = new Target(14);
        locker.SetLockedTarget(distant);
        Tick(locker);
        Require(locker.CurrentTarget() == null && UnityEngine.Physics.Queries == 0, "Distance reset changed");

        var manual = new Target(5);
        Candidates(dead, knockedOut, manual);
        locker.HandleSetTarget();
        Require(locker.CurrentTarget() == manual && motion.Strafing, "Initial capture should skip dead and knocked-out targets");
        Candidates(dead, knockedOut);
        locker.SwitchTarget(-100);
        Require(locker.CurrentTarget() == manual, "Mouse switching selected an unavailable target");
        Console.WriteLine("PASS: death, knockout, nearest enemy, filtering, UI/movement/health update, no replacement, no background search, manual unlock/capture, player death, distance reset, mouse filtering.");
    }
}
