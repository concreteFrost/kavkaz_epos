public interface ICombatMovement : IAIMovement, IStrafeMovement, IDodgeMovement, IJumpState
{
    bool IsTurning { get; set; }
}
