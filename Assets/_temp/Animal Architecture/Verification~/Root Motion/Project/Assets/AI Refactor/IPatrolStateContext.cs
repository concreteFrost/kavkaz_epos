using UnityEngine;

public interface IPatrolStateContext
{
    Transform self { get; }
    Vector3 permamentPosition { get; }
    IAIMovement Motor { get; }
    IAINavigation agentController { get; }
    IEnemyPerception fov { get; }
    IEnemyNotifier notifierManager { get; }
    EnemyPatrolHandler PatrolHandler { get; }
}
