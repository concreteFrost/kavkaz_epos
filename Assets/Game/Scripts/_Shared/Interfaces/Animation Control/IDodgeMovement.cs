using UnityEngine;
public interface IDodgeMovement : ICharacterMovement
{
    bool IsDodging { get; set; }
    void Dodge(Vector2 direction);
}
