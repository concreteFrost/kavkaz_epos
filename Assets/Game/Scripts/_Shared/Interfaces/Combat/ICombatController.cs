using System;

/// <summary>Жизненный цикл атаки независимо от оружия, коллайдера или снаряда.</summary>
public interface ICombatController
{
    bool IsAttacking { get; set; }
    bool CanCancelAttack { get; set; }
    void EndAttack();
    void ForceAttackCancel();
    event Action OnAttackEnd;
}
