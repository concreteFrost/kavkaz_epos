using UnityEngine;
public interface IFriendlyPatrolContext
{
    IAIMovement motor { get; }
    IAINavigation agentController { get; }
    Vector3 homePosition { get; }
}
