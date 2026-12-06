using UnityEngine;

public class AnimalCombatController : BaseMeleeCombatController
{
    [SerializeField] private AttackSO attackSet;
    [SerializeField] private DamageCollider damageCollider;
    [SerializeField, Min(0f), Tooltip("Базовый урон естественных атак до применения силы и множителя атаки.")]
    private float baseDamage;

    private AnimalMotor motor;
    private AnimalAnimatorController animatorController;
    private CharacterStatsController stats;
    private IAttackSource attackSource;
    public bool IsPowerAttack { get; private set; }

    public override AttackSO AttackSet => attackSet;
    public bool IsConfigured => attackSet != null && damageCollider != null;

    public void Init(AnimalMotor motor, AnimalAnimatorController animatorController,
        CharacterStatsController stats, IDamagable damageController, IAttackSource attackSource)
    {
        this.motor = motor;
        this.animatorController = animatorController;
        this.stats = stats;
        this.damageController = damageController;
        this.attackSource = attackSource;
        damageCollider.Init();
        animatorController.InitCombat();
        ResetCombo();
    }

    protected override bool CanStartAttack() => damageController != null &&
        !damageController.IsDamaged && !damageController.IsKnockedOut && !damageController.IsDead;

    protected override void PlayAttack(WeaponAttack attack, int index, bool power)
    {
        if (attack?.animationInfo?.clip == null || attack.animationInfo.animationSpeed <= 0f ||
            !animatorController.PlayAttack(attack))
        {
            ForceAttackCancel();
            return;
        }

        IsPowerAttack = power;
    }

    public void BeginHit()
    {
        DamageData data = CurrentAttack.damageData;
        data.SetFinalDamage(baseDamage, stats.Strength.CurrentMax);
        damageCollider.EnableCollider(data, attackSource.TargetsToIgnore, attackSource);
    }

    public void EndHit()
    {
        if (damageCollider != null) damageCollider.DisableCollider();
    }

    protected override void CancelHit() => EndHit();

    private void OnDisable()
    {
        ForceAttackCancel();
        if (motor != null)
        {
            motor.StopMove = false;
            motor.BlockRotation = false;
            motor.SetAttackMotion(null, false);
        }
        if (animatorController != null) animatorController.CancelAttack();
    }
}
