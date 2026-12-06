public interface IInterruptionContext
{
    ICombatMovement motor { get; }
    ICharacterAnimator AnimatorController { get; }
    IEnemyPerception fov { get; }
    IEnemyNotifier notifierManager { get; }
    EnemyIdleHandler IdleHandler { get; }
}
