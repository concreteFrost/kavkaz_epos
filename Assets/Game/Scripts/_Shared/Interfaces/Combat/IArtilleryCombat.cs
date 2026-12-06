public interface IArtilleryCombat
{
    bool CanLaunch();
    bool IsTargetInLaunchRange(IDamagable target);
    void TryLaunch(IDamagable target);
}
