using UnityEngine;

public interface IChaseStateContext
{
    Transform self { get; }
    IAIMovement Motor { get; }
    IEnemyPerception fov { get; }
    IDamagable damageController { get; }
    EnemyChaseHandler ChaseHandler { get; }
}
