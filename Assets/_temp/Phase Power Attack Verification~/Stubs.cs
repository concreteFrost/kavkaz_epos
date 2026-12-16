using System;
using System.Collections;
using System.Collections.Generic;
namespace UnityEngine
{
    public class MonoBehaviour
    {
        private readonly List<Coroutine> coroutines = new List<Coroutine>();
        public bool isActiveAndEnabled = true;
        public string name = "Test";
        public Transform transform = new Transform();
        public int ActiveCoroutines => coroutines.Count;
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            var coroutine = new Coroutine { Routine = routine };
            if (routine.MoveNext()) coroutines.Add(coroutine);
            return coroutine;
        }
        public void StepCoroutines()
        {
            foreach (var coroutine in coroutines.ToArray())
            {
                if (!coroutine.Routine.MoveNext()) coroutines.Remove(coroutine);
            }
        }
        public void StopAllCoroutines()
        {
            foreach (var coroutine in coroutines) (coroutine.Routine as IDisposable)?.Dispose();
            coroutines.Clear();
        }
        protected static T FindAnyObjectByType<T>() where T : class => null;
        protected static GameObject Instantiate(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            var result = new GameObject { Services = prefab.Factory() };
            GameObject.Spawned.Add(result.Services);
            return result;
        }
    }
    public class Coroutine { public IEnumerator Routine; }
    public class GameObject
    {
        public static readonly List<EnemyServiceLocator> Spawned = new List<EnemyServiceLocator>();
        public Func<EnemyServiceLocator> Factory = () => new EnemyServiceLocator();
        public EnemyServiceLocator Services;
        public T GetComponent<T>() where T : class => Services as T;
    }
    public struct Quaternion { public static Quaternion identity => default; }
    public struct Color { public static Color yellow => default; }
    public static class Gizmos { public static Color color; public static void DrawSphere(Vector3 position, float radius) { } }
    public class WaitForSeconds { public WaitForSeconds(float seconds) { } }
    public class ScriptableObject { }
    public static class Resources { public static T[] LoadAll<T>(string path) => Array.Empty<T>(); }
    public class Transform { public Vector3 position; public Vector3 forward = new Vector3(0f, 0f, 1f); }
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float scale) => new Vector3(a.x * scale, a.y * scale, a.z * scale);
        public float sqrMagnitude => x*x+y*y+z*z; public static Vector3 operator -(Vector3 v) => new Vector3(-v.x,-v.y,-v.z); public Vector3 normalized
        {
            get
            {
                float length = (float)Math.Sqrt(x * x + y * y + z * z);
                return length > 0f ? new Vector3(x / length, y / length, z / length) : default;
            }
        }
        public static float Distance(Vector3 a, Vector3 b)
        {
            var delta = a - b;
            return (float)Math.Sqrt(delta.x * delta.x + delta.y * delta.y + delta.z * delta.z);
        }
    }
    public sealed class SerializeField : Attribute { }
    public sealed class HideInInspector : Attribute { }
    public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public sealed class MinAttribute : Attribute { public MinAttribute(float min) { } }
    public sealed class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    public static class Debug
    {
        public static void LogError(string message, object context) => throw new Exception(message);
        public static void Log(string message, object context) { }
    }
    public static class Time { public static float time; public static float deltaTime = 0.02f; }
    public static class Random
    {
        public static readonly Queue<int> Choices = new Queue<int>();
        public static readonly Queue<float> Values = new Queue<float>();
        public static int Calls;
        public static int ValueCalls;
        public static float value
        {
            get
            {
                ValueCalls++;
                return Values.Count > 0 ? Values.Dequeue() : 0.5f;
            }
        }
        public static Vector3 insideUnitSphere => new Vector3(0.2f, 0.1f, 0.3f);
        public static float Range(float min, float max) => min;
        public static int Range(int min, int max)
        {
            Calls++;
            int choice = Choices.Count > 0 ? Choices.Dequeue() : min;
            if (choice < min || choice >= max) throw new Exception("Random choice outside requested range");
            return choice;
        }
    }
    public static class Mathf
    {
        public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f); public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
    }
}

namespace Unity.VisualScripting { }
namespace UnityEngine.Scripting.APIUpdating
{
 public sealed class MovedFromAttribute : Attribute { public MovedFromAttribute(bool autoUpdateAPI, string sourceNamespace = null, string sourceAssembly = null, string sourceClassName = null) { } }
}
public class EnemyServiceLocator { }
public class AttackSO : UnityEngine.ScriptableObject { }
public class SpellProjectileSO : UnityEngine.ScriptableObject { }
public class BaseAISpecialMove { public virtual void OnFightEnded() { } }
public class CharacterLifecycle { public Action<bool> AliveStateChanged; }
public interface IAttackSource { }
public interface IModifiedStat { }
public enum StatType { Health }
public enum ModifiedModelType { Health }
public enum OperationType { Positive, Negative }
public class CharacterStatsController { public HealthModel Health = new HealthModel(100f); }
public class CharacterBehaviourStatsSO
{
 public float initialDodgeChance = 0.2f;
 public int minPunchesCount = 1, maxPunchesCount = 4;
 public float powerAttackChanceMultiplier = 0.05f, dodgeChanceMultiplier = 0.15f;
 public float maxDistanceInCombat = 8f, emitAttackRange = 10f;
}
