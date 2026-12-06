using UnityEngine;

public interface IWaitForTargetContext
{
    Transform self { get; }
    IAIMovement Motor { get; }
    IAINavigation agentController { get; }
    IEnemyPerception fov { get; }
    EnemyWaitForTargetHandler WaitHandler { get; }
}
