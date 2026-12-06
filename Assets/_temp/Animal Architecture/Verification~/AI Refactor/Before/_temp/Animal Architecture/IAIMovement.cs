using UnityEngine;

public interface IAIMovement : ICharacterMovement
{
    void MoveCharacter(Vector3 destination);
    bool TryMoveTo(Vector3 destination);
    bool TryMoveTo(Vector3 destination, out float pathDistance);
    void SetLockTarget(Transform target);
    void ResetLockTarget();
    void ResetSprint();
}
