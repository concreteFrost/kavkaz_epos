using System;
using System.Collections;
using UnityEngine;


public abstract class BaseDamageController : MonoBehaviour, IDamagable
{
    protected Transform self;
    protected CharacterStatsController stats;
    protected Collider damagableCollider;

    [SerializeField] protected Transform aimPosition;
    protected CharacterAnimatorController animatorController;
    protected CharacterStatsModifier statsModifier;
    protected CharacterAudioManager characterAudioManager;

    [SerializeField] protected Transform defaultTransformParent;

    [SerializeField] protected DamagableSurfaceSO damageImpactType;

    #region IDamagable Contract
    public Collider DamageCollider() => damagableCollider;
    // Цели без данных о движении сохраняют обычное получение наземного урона.
    public virtual bool HasGroundContact => true;
    public IShield Protection { get; set; } = null;

    public bool IsDead { get; set; }
    public bool IsDamaged { get; set; }
    public CharacterType CharacterType { get; set; }
    public Transform GetAimTransform() => aimPosition;
    public Transform GetOrigin() => transform;

    public event Action<IAttackSource> DamageTaken;
    public bool IsKnockedOut { get; set; }
    public bool InBlockingWindow { get; set; }
    public bool CanPlayDamagedAnimation { get; set; }
    public IUiProvider HealthProviderUI { get; set; }
    public DamagableSurfaceSO ImpactVFX() => damageImpactType;
    #endregion

    public static Action<IDamagable> NotifySource;

    protected void BaseInit(CharacterAnimatorController animatorController, CharacterStatsModifier statsModifier, CharacterStatsController statsController, Transform self, CharacterAudioManager characterAudioManager)
    {
        this.animatorController = animatorController;
        this.statsModifier = statsModifier;
        this.stats = statsController;
        this.self = self;
        this.characterAudioManager = characterAudioManager;
        CanPlayDamagedAnimation = true;

        damagableCollider = GetComponent<Collider>();

        CharacterType = this.stats.statsSO.characterType;

        if (aimPosition == null)
        {
            Debug.LogError("Назначьте точку получения урона.", this);
        }

    }

    protected virtual void Awake()
    {
        damagableCollider = GetComponent<Collider>();
    }



    public virtual void PerformKnockout(Vector3 source, float impactForce) { }

    protected float GetBalanceDamageValue(BalanceDamageType type)
    {
        switch (type)
        {
            case BalanceDamageType.Low:
                return 20;

            case BalanceDamageType.High:
                return 40;

            case BalanceDamageType.Extreme:
                return 100;

            case BalanceDamageType.Blocked:
                return 10;

            default:
                return 0;
        }
    }


    public void ToggleDamagableCollider(bool isActive) { }

    public void ResetOriginPosition()
    {
        GetOrigin().SetParent(defaultTransformParent);
        GetOrigin().localPosition = Vector3.zero;
        GetOrigin().localRotation = Quaternion.identity;
    }

    public virtual void TakeDamage(DamageData damageData, IAttackSource source)
    {

       

        if (damageData.statusEffectData != null)
        {
            statsModifier.GetAndApplyStatusEffect(damageData.statusEffectData);
        }

        stats.Health.ChangeCurrent(damageData.finalDamage, OperationType.Negative);

        InvokeDamageTaken(source);

        if(source != null) 
            VFXManager.ImpactResolved?.Invoke(ImpactVFX(), GetAimTransform().position, -source.Source().forward);

    }

    

    public void TakeMaxDamage()
    {
        if (IsDead || stats.Health.Current <= 0f) return;

        stats.Health.ChangeCurrent(stats.Health.CurrentMax, OperationType.Negative);
        PlayStabbedSound();
        InvokeDamageTaken(null);
    }

    protected void InvokeDamageTaken(IAttackSource source)
    {
        DamageTaken?.Invoke(source);
    }

    protected abstract bool IsDamagingBlocked();

    protected void HandleGetDamaged(BalanceDamageType balanceDamageType)
    {
        PlayStabbedSound();

        bool stagger = stats.Balance.ApplyBalanceDamage(GetBalanceDamageValue(balanceDamageType));

        if (!stagger) return;

        characterAudioManager.PlayGetHit();

        PlayDamageReaction(balanceDamageType);
    }

    protected abstract void PlayDamageReaction(BalanceDamageType balanceDamageType);

    protected void PlayStabbedSound() => characterAudioManager.PlayDamage(stats.Health.Current <= 0 ? 1 : 0);

}
