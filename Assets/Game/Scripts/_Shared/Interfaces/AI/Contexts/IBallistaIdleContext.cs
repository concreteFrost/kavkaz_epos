using UnityEngine;
public interface IBallistaIdleContext
{
    IAIMovement Motor { get; }
    IEnemyPerception fov { get; }
    EnemyIdleHandler IdleHandler { get; }
    EnemyCombatHandler CombatHandler { get; }
    Vector3 permamentForward { get; }
}
