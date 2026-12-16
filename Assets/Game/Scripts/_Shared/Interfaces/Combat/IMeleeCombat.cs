using System;

public interface IMeleeCombat : ICombatController
{
    AttackSO AttackSet { get; }
    void OverrideAttackSet(AttackSO attackSet);
    object AttackIdentity { get; }
    WeaponAttack CurrentAttack { get; }
    bool ShouldPlayAttackAudio { get; }
    float AttackBufferTime { get; set; }
    void PerformAttack(bool loopCombo = false, Func<WeaponAttack, bool> canStartComboAttack = null);
    void PerformPowerAttack();
    void ResetCombo();
}
