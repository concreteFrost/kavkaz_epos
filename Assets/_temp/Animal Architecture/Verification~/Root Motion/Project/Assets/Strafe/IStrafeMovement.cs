using UnityEngine;
public interface IStrafeMovement
{
    Coroutine strafeCoroutine { get; }
    bool CanMoveBackward { get; }
    void SetStrafe(bool active);
    void StartStrafe(Transform self, Transform target);
    void StopStrafe();
    void MoveLocal(Vector3 direction);
}
