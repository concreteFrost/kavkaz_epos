using System.Collections;
using UnityEngine;

public abstract class BaseHumanoidDamageController : BaseDamageController
{
    protected IHumanoidMovement motor;
    protected bool damageBlocked;

    public override bool HasGroundContact => motor == null || motor.HasGroundContact;

    protected abstract float DamageCooldown();

    protected void BaseInit(BaseHumanoidAnimatorController animatorController, CharacterStatsModifier statsModifier, CharacterStatsController statsController, Transform self, IHumanoidMovement motor, CharacterAudioManager characterAudioManager)
    {
        this.motor = motor;
        base.BaseInit(animatorController, statsModifier, statsController, self, characterAudioManager);
    }

    protected override void PlayDamageReaction(BalanceDamageType balanceDamageType)
    {
        string animClipName = GetDamageAnimation(balanceDamageType);
        if (animClipName == null) return;

        animatorController.PlayClipCrossFade(animClipName);
        StartCoroutine(DamagedCoroutine(animClipName));
    }

    protected IEnumerator DamageCooldownCoroutine()
    {
        damageBlocked = true;
        yield return new WaitForSeconds(DamageCooldown());
        damageBlocked = false;
    }

    protected IEnumerator DamagedCoroutine(string animationName)
    {
        animatorController.Animator().applyRootMotion = true;
        IsDamaged = true;
        yield return AnimatorUtils.WaitForAnimationEnd(animatorController.Animator(), animationName, AnimatorParameters.damageLayer);
        animatorController.Animator().applyRootMotion = false;
        IsDamaged = false;
    }

    private string GetDamageAnimation(BalanceDamageType balanceDamage)
    {
        switch (balanceDamage)
        {
            case BalanceDamageType.None: return null;
            case BalanceDamageType.Low: return AnimatorParameters.lowDamageClip;
            case BalanceDamageType.High: return AnimatorParameters.midDamageClip;
            case BalanceDamageType.Extreme: return AnimatorParameters.highDamageClip;
            case BalanceDamageType.Blocked: return AnimatorParameters.shieldDamageClip;
            default: return null;
        }
    }


}
