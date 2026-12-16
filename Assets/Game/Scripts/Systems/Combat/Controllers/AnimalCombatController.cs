using UnityEngine;

public class AnimalCombatController : BaseMeleeCombatController
{
    [SerializeField] private AttackSO attackSet;
    private AttackSO attackSetOverride;
    [SerializeField] private BaseDamageCollider damageCollider;
    [SerializeField, Min(0f), Tooltip("Базовый урон естественных атак до применения силы и множителя атаки.")]
    private float baseDamage;

    private AnimalMotor motor;
    private AnimalAnimatorController animatorController;
    private CharacterStatsController stats;
    private IAttackSource attackSource;
    private ICharacterAudio audioManager;
    public bool IsPowerAttack { get; private set; }

    public override AttackSO AttackSet => attackSetOverride != null ? attackSetOverride : attackSet;
    public override void OverrideAttackSet(AttackSO value) => attackSetOverride = value;
    public bool IsConfigured => attackSet != null && damageCollider != null;

    public void Init(AnimalMotor motor, AnimalAnimatorController animatorController,
        CharacterStatsController stats, IDamagable damageController, IAttackSource attackSource, ICharacterAudio audioManager)
    {
        this.motor = motor;
        this.animatorController = animatorController;
        this.stats = stats;
        this.damageController = damageController;
        this.attackSource = attackSource;
        this.audioManager = audioManager;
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

    public override void BeginHit()
    {
        DamageData data = CurrentAttack.damageData;
        data.SetFinalDamage(baseDamage, stats.Strength.CurrentMax);
        damageCollider.EnableCollider(data, attackSource.TargetsToIgnore, attackSource, CurrentAttack.attackOrigin);
        PlayHitVfx(CurrentAttack.attackOrigin == AttackOrigin.ground ? motor.transform : damageCollider.transform);
    }

    public override void EndHit()
    {
        if (damageCollider != null) damageCollider.DisableCollider();
    }

    public override void PlayAttackSound()
    {
        if (CurrentAttack != null && !CurrentAttack.overrideAudioEvent.IsNull)
        {
            AudioEventPlayer.Play3DOneShot(CurrentAttack.overrideAudioEvent, gameObject);
            return;
        }
        if (audioManager == null) return;
        if (IsPowerAttack) audioManager.PlayPowerAttack();
        else audioManager.PlayAttack();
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
