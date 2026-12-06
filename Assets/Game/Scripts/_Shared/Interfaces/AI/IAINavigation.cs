using UnityEngine;

public interface IAINavigation
{
    bool IsOnNavMesh { get; }
    bool HasActivePath { get; }
    int AgentTypeId { get; }
    bool TryProjectToNavMesh(Vector3 target, float sampleDistance, out Vector3 position);
    bool TryMoveTo(Vector3 destination);
    bool TryGetPathDistance(Vector3 destination, out float distance);
    bool HasReachedDestination(float tolerance = 0.1f);
    bool HasCompletePath(Vector3 from, Vector3 destination);
    bool CanMoveDirectly(Vector3 destination);
}
