using UnityEngine;

// Изолированные зависимости навигации: тесты используют настоящий AnimalMotor,
// но не создают NavMesh и не проверяют перемещение.
public class AgentController
{
    public float MoveSpeed, Speed;
    public bool IsOnNavMesh;
    public Vector3 Velocity;
    public void SetSpeed(float value) { }
    public void SetStopped(bool value) { }
    public void SendAgentToPosition(Vector3 value) { }
    public bool TryMoveTo(Vector3 value) => false;
    public bool TryMoveTo(Vector3 value, out float distance) { distance = 0f; return false; }
    public void StopAgent() { }
    public void MoveAgentToPosition(Vector3 value) { }
}
public class CharacterStatsController { public SpeedModel Speed; }
public class SpeedModel { public float WalkSpeed, RunSpeed, StrafeSpeed; }
public interface IDamagable
{
    bool IsDead { get; set; }
    bool IsDamaged { get; set; }
    bool IsKnockedOut { get; set; }
}
