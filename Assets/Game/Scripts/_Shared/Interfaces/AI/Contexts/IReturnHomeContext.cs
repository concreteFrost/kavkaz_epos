using UnityEngine;

public interface IReturnHomeContext
{
    Transform self { get; }
    Vector3 permamentPosition { get; }
    IAIMovement Motor { get; }
    IAINavigation agentController { get; }
    IEnemyPerception fov { get; }
}
