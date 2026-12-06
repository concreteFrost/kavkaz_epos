using UnityEngine;

public interface IEnemyCombatStateContext
{
    Transform self { get; }
    IAIMovement Motor { get; }
    IStrafeMovement CombatMovement { get; }
    IDodgeMovement DodgeMovement { get; }
    IJumpState JumpState { get; }
    IEnemyPerception fov { get; }
    IAINavigation agentController { get; }
    EnemyCombatHandler CombatHandler { get; }
    IMeleeCombat Combat { get; }
    ICombatDefense Defense { get; }
    ICharacterAudio CombatVoice { get; }
}
