using UnityEngine;
public interface IMoveToTargetContext
{
    Transform self { get; }
    IAIMovement Motor { get; }
    IEnemyPerception fov { get; }
    IAINavigation agentController { get; }
    IEnemyNotifier notifierManager { get; }
}
