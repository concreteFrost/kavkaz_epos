using UnityEngine;
public interface IStrafeStateContext
{
    Transform self { get; }
    IAIMovement Motor { get; }
    IStrafeMovement CombatMovement { get; }
    IEnemyPerception fov { get; }
    ICombatDefense Defense { get; }
    EnemyStrafeHandler StrafeHandler { get; }
    float StationaryChance { get; }
}
