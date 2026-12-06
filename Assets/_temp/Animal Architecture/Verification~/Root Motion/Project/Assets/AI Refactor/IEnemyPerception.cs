public interface IEnemyPerception
{
    IDamagable currentTarget { get; }
    void CheckTargets();
    bool IsTargetVisible();
    void SetLockedTarget(IDamagable target);
    void ResetLockedTarget();
    void StartCheckCooldown();
}
