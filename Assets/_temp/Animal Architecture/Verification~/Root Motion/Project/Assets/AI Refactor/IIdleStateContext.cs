using UnityEngine;

public interface IIdleStateContext
{
    IAIMovement Motor { get; }
    IEnemyPerception fov { get; }
    IEnemyNotifier notifierManager { get; }
    ICharacterAudio audioManager { get; }
    EnemyIdleHandler IdleHandler { get; }
    EnemyCombatHandler CombatHandler { get; }
    ISpecialActionAnimator SpecialActionAnimator { get; }
    Vector3 permamentForward { get; }
}
