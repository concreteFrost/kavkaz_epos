using UnityEngine;

public interface ILocalMovement
{
    float LocalMoveSpeed { get; }
    void SetStrafe(bool active);
    void MoveLocal(Vector3 direction);
}
