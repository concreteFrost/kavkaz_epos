/// <summary>Множитель урона и расход выносливости ближних атак: удары серии равны между собой, силовая атака сильнее и дороже.</summary>
public static class AttackComboFormula
{
    private const float ComboAttackBonus = 0f;
    private const float PowerAttackBonus = 0.3f;

    private const float ComboStaminaCost = 5f;
    private const float PowerStaminaCost = 10f;

    public static float GetDamageMultiplier(bool isPowerAttack) => isPowerAttack ? PowerAttackBonus : ComboAttackBonus;

    public static float GetStaminaCost(bool isPowerAttack) => isPowerAttack ? PowerStaminaCost : ComboStaminaCost;

    /// <summary>Заклинание стоит как один удар серии.</summary>
    public static float SpellStaminaCost => ComboStaminaCost;
}
