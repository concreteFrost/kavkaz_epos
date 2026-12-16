using System;

namespace UnityEngine
{
    public class MonoBehaviour
    {
        public bool isActiveAndEnabled = true;
        public Transform transform = new Transform();
        public int CoroutineStops;
        public void StopAllCoroutines() => CoroutineStops++;
        protected static T FindAnyObjectByType<T>() where T : class => null;
    }

    public class Transform { public Vector3 position; }
    public struct Vector3 { public static float Distance(Vector3 a, Vector3 b) => 0f; }
    public sealed class SerializeField : Attribute { }
    public sealed class HideInInspector : Attribute { }
    public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public static class Debug { public static void LogError(string message, object context) => throw new Exception(message); }
    public static class Time { public static float deltaTime = 0.02f; }
    public static class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
    }
}

public class EnemyStateContext { public UnityEngine.Transform self = new UnityEngine.Transform(); }
public class EnemyBrainContext : EnemyStateContext
{
    public TestDamage damageController = new TestDamage();
    public TestMotor motor = new TestMotor();
    public TestFov fov = new TestFov();
    public TestStats stats = new TestStats();
}
public class TestDamage { public bool IsDead; }
public class TestMotor { public bool IsJumping; }
public class TestFov { public object currentTarget = new object(); }
public class TestStats { public HealthModel Health = new HealthModel(100f); }
public class AttackSO { }
public class EnemySpecialAction { }
public interface IModifiedStat { }
public enum StatType { Health }
public enum ModifiedModelType { Health }
public enum OperationType { Positive, Negative }
public class PlayerServiceLocator : UnityEngine.MonoBehaviour { }
public class TestPlayer { public PlayerServiceLocator serviceLocator = new PlayerServiceLocator(); }
public class GameRunner
{
    public static GameRunner Instance = new GameRunner();
    public TestPlayer Player = new TestPlayer();
}
