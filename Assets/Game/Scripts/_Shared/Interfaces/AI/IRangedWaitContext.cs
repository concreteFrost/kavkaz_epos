using UnityEngine;
public interface IRangedWaitContext
{
    Transform self { get; }
    IAIMovement Motor { get; }
    IStrafeMovement CombatMovement { get; }
    IEnemyPerception fov { get; }
    IAINavigation agentController { get; }
    IEmitter emitter { get; }
    ISpellInventory spellInventory { get; }
    EnemyWaitForTargetHandler WaitHandler { get; }
}
