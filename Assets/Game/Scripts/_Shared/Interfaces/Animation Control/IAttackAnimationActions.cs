public interface IAttackAnimationActions : ICombatController
{
    WeaponAttack CurrentAttack { get; }
    bool IsPowerAttack { get; }
    bool ShouldPlayAttackAudio { get; }
    void BeginHit();
    void EndHit();
    void PlayAttackSound();
}
