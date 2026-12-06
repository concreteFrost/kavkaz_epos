using System.Collections;
using UnityEngine;

public class AnimalDamageController : BaseDamageController
{
    private AnimalAnimatorController animalAnimator;
    private Coroutine damagedCoroutine;

    public void Init(Transform self, CharacterStatsController statsController, CharacterStatsModifier statsModifier,
        AnimalAnimatorController animatorController, CharacterAudioManager audioManager, AiHealthUI healthUI)
    {
        BaseInit(animatorController.Controller(), statsModifier, statsController, self, audioManager);
        animalAnimator = animatorController;
        HealthProviderUI = healthUI;
    }

    protected override bool IsDamagingBlocked() => IsDead || InBlockingWindow;

    public override void TakeDamage(DamageData damageData, IAttackSource source)
    {
        if (IsDamagingBlocked()) return;

        NotifySource?.Invoke(this);
        base.TakeDamage(damageData, source);

        if (IsDead)
        {
            PlayStabbedSound();
            return;
        }

        HandleGetDamaged(damageData.balanceDamageType);
    }

    protected override void PlayDamageReaction(BalanceDamageType balanceDamageType)
    {
        if (!CanPlayDamagedAnimation) return;

        ResetDamageReaction();
        if (!animalAnimator.TryPlayDamage(out string stateName, out int layer)) return;
        damagedCoroutine = StartCoroutine(DamagedCoroutine(stateName, layer));
    }

    private IEnumerator DamagedCoroutine(string stateName, int layer)
    {
        IsDamaged = true;
        yield return AnimatorUtils.WaitForAnimationEnd(animatorController.Animator(), stateName, layer);
        animalAnimator.FinishDamage();
        IsDamaged = false;
        damagedCoroutine = null;
    }

    public void ResetDamageReaction()
    {
        if (damagedCoroutine != null)
            StopCoroutine(damagedCoroutine);

        damagedCoroutine = null;
        IsDamaged = false;
        if (animalAnimator != null) animalAnimator.FinishDamage();
    }

    private void OnDisable() => ResetDamageReaction();
}
