using UnityEngine;

public interface ICharacterMovement
{
    bool StopMove { get; set; }
    bool BlockRotation { get; set; }
    bool IsSprinting { get; set; }

    void StopMovement();
    void RotateToDirection(Vector3 direction);
    void RotateToTarget(Vector3 targetPosition);
}
