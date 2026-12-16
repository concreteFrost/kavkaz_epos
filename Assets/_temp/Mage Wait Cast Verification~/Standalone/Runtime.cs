using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine
{
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { }
    public class Coroutine { public IEnumerator Routine; }
    public class Transform { public Vector3 position; }
    public struct Vector3
    {
        public float x, y, z;
        public static float Distance(Vector3 a, Vector3 b) => (float)Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)+(a.z-b.z)*(a.z-b.z));
    }
    public class GameObject
    {
        public Transform transform = new Transform();
        public GameObject(string name) { }
        public T AddComponent<T>() where T : MonoBehaviour, new() => new T { transform = transform };
    }
    public class MonoBehaviour
    {
        public Transform transform = new Transform();
        private static readonly List<Coroutine> Active = new List<Coroutine>();
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            var handle = new Coroutine { Routine = routine };
            if (routine.MoveNext()) Active.Add(handle);
            return handle;
        }
        public void StopCoroutine(Coroutine handle) => Active.Remove(handle);
        public static void Step()
        {
            foreach (var handle in Active.ToArray())
                if (Active.Contains(handle) && !handle.Routine.MoveNext()) Active.Remove(handle);
        }
    }
}
namespace UnityEditor
{
    public static class EditorApplication
    {
        public static void Exit(int code)
        {
            Console.WriteLine(System.IO.File.ReadAllText("../result.txt"));
            Environment.Exit(code);
        }
    }
}
public static class Program
{
    public static void Main()
    {
        var probe = new CastWaitProbe();
        var routine = (IEnumerator)typeof(CastWaitProbe).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(probe, null);
        for (int frame = 0; frame < 100; frame++)
        {
            if (!routine.MoveNext()) return;
            UnityEngine.MonoBehaviour.Step();
        }
        throw new Exception("Verification did not complete in 100 frames");
    }
}
