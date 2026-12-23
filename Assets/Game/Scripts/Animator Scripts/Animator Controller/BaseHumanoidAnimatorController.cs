using System.Collections.Generic;
using UnityEngine;

public abstract class BaseHumanoidAnimatorController : CharacterAnimatorController, IFootstepProvider
{
    #region Fields

    protected AnimatorOverrideController overrideController;
    private AnimationClip armedBaseClip;
    private const string ArmedClipName = "Armed";
    private AnimationClip defaultIdleClip;
    private const string IdleClipName = "Idle";
    protected CharacterAudioManager audioManager;

    protected IHumanoidMovement movement;
    protected ITargetLocker targetLocker;
    protected IDamagable damagable;
    protected IHumanoidMeleeCombat attackSource;
    protected IPushable pushReceiver;

    float lastFootstep;
    float footstep;
    private float armedLayerWeight = 1f;

    /// <summary>Персонаж стоит на ногах, поэтому допустимы движения всем телом: развороты и поклоны.</summary>
    public bool IsStanding { get; private set; } = true;

    #endregion

    #region  IFootstepProvider Contract
    public event System.Action<IFootstepProvider, Vector3> FootstepOccurred;
    #endregion

    #region Abstract

    public abstract void UpdateAnimatorParameters();

    #endregion

    #region Public API

    public virtual void Init(
        Animator animator,
        AnimatorOverrideController overrideController,
        CharacterAudioManager audioManager,
        IHumanoidMovement motor,
        IHumanoidMeleeCombat combatController,
        ITargetLocker targetLock,
        IDamagable damageController,
        IPushable pushReceiver
    )
    {
        base.Init(animator);
        this.overrideController = overrideController;
        CacheArmedBaseClip();
        this.audioManager = audioManager;

        //overrideController = new AnimatorOverrideController(animator.runtimeAnimatorController);

        animator.updateMode = AnimatorUpdateMode.Fixed;
        animator.runtimeAnimatorController = overrideController;

        this.movement = motor;
        this.targetLocker = targetLock;
        this.damagable = damageController;
        this.attackSource = combatController;
        this.pushReceiver = pushReceiver;


    }

    #endregion

    #region State Updates

    protected void UpdateLocomotionState(IHumanoidMovement locomotion)
    {
        // Крутой склон завершает полёт при касании, но не становится проходимой опорой.
        bool groundedForAnimation = locomotion.IsGrounded || (!locomotion.IsJumping && locomotion.HasGroundContact);

        animator.SetBool(AnimatorParameters.IsDodging, locomotion.IsDodging);
        animator.SetBool(AnimatorParameters.IsSprinting, locomotion.IsSprinting);
        animator.SetBool(AnimatorParameters.IsGrounded, groundedForAnimation);
        animator.SetBool(AnimatorParameters.IsTurning, locomotion.IsTurning);
        animator.SetBool(AnimatorParameters.IsDancing, locomotion.IsDancing);

        animator.SetFloat(AnimatorParameters.GroundDistance,
            groundedForAnimation ? locomotion.GroundContactDistance : locomotion.GroundDistance);

        animator.SetFloat(
            AnimatorParameters.InputHorizontal,
            locomotion.HorizontalSpeed,
            locomotion.AnimationSmooth,
            Time.deltaTime
        );

        animator.SetFloat(
            AnimatorParameters.InputVertical,
            locomotion.VerticalSpeed,
            locomotion.AnimationSmooth,
            Time.deltaTime
        );

        animator.SetFloat(
            AnimatorParameters.InputMagnitude,
            locomotion.InputMagnitude,
            locomotion.AnimationSmooth,
            Time.deltaTime
        );

        animator.SetFloat(AnimatorParameters.DodgeX, locomotion.DodgeX);
        animator.SetFloat(AnimatorParameters.DodgeY, locomotion.DodgeY);

        animator.SetBool(AnimatorParameters.IsStrafing, locomotion.IsStrafing);

        this.footstep = animator.GetFloat("Footstep");

        if (Mathf.Abs(footstep) < .00001f) footstep = 0;

        if (lastFootstep < 0.7f && footstep >= 0.7f)
        {
            audioManager.PlayWalk();
            if (groundedForAnimation && !locomotion.IsJumping)
                FootstepOccurred?.Invoke(this, animator.transform.position);
        }

        lastFootstep = footstep;


    }

    protected void UpdateCombatState(IHumanoidMeleeCombat combatController)
    {
        animator.SetBool(AnimatorParameters.IsWeaponed, combatController.IsWeaponed);
        animator.SetBool(AnimatorParameters.IsShieldRaised, combatController.IsShieldRaised);
        UpdateArmedLayerWeight();
    }

    /// <summary>Задаёт вес слоя с позой удержания оружия; слой плавно переходит к нему.</summary>
    public void SetArmedLayerWeight(float weight) => armedLayerWeight = weight;

    private void UpdateArmedLayerWeight()
    {
        float currentWeight = animator.GetLayerWeight(AnimatorParameters.armedLayer);
        if (Mathf.Approximately(currentWeight, armedLayerWeight)) return;

        animator.SetLayerWeight(
            AnimatorParameters.armedLayer,
            Mathf.MoveTowards(currentWeight, armedLayerWeight, Time.deltaTime / AnimatorParameters.transitionSpeed));
    }

    protected void UpdateDamageState(IDamagable damageController)
    {
        animator.SetBool(AnimatorParameters.IsDamaged, damageController.IsDamaged);
        animator.SetBool(AnimatorParameters.IsDead, damageController.IsDead);
        animator.SetBool(AnimatorParameters.IsPushed, pushReceiver.IsPushed);
    }

    #endregion

    #region Playback

    public void PlayTalk()
    {
        var randomReaction = Random.Range(0, 3);
        animator.CrossFade(
            $"Reply Dialogue_{randomReaction}",
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.dialogueLayer
        );
    }

    public void PlayThankYou()
    {
        // Поклон задействует ноги: сидящий или лежащий персонаж из-за него вскочил бы.
        if (!IsStanding)
        {
            PlayTalk();
            return;
        }

        var randomReaction = Random.Range(0, 1);
        animator.CrossFade(
            $"Reply Thank You_{randomReaction}",
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.motionLayer
        );
    }

    /// <summary>Проигрывает шаги разворота на месте; само вращение корпуса выполняет вызывающий код.</summary>
    public void PlayTurn(bool isRight, bool isHalfTurn)
    {
        string state = isHalfTurn
            ? (isRight ? AnimatorParameters.turnRightHalfState : AnimatorParameters.turnLeftHalfState)
            : (isRight ? AnimatorParameters.turnRightQuarterState : AnimatorParameters.turnLeftQuarterState);

        // Время перехода в секундах: клип короткий, а CrossFade считает его в долях текущего состояния.
        animator.CrossFadeInFixedTime(state, AnimatorParameters.turnTransitionSpeed, AnimatorParameters.motionLayer, 0f);
    }

    public void ResetAnimator()
    {
        //animator.CrossFade("Free Locomotion", AnimatorParameters.transitionSpeed, AnimatorParameters.motionLayer);

        animator.CrossFade(
            "Free Locomotion",
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.motionLayer
        );

        // Реплики играют на отдельном слое верха тела, поэтому прерываем их отдельно.
        animator.CrossFadeInFixedTime(
            AnimatorParameters.emptyDialogueState,
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.dialogueLayer
        );
    }

    #endregion

    #region Overrides

    public void OverrideAttack(WeaponAttack attack, string name)
    {
        var stateName = name;

        overrideController[stateName] = attack.animationInfo.clip;
        animator.speed = attack.animationInfo.animationSpeed;

        animator.CrossFadeInFixedTime(
            stateName,
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.combatLayer
        );
    }

    public void OverrideSpell(SpellProjectileSO spell)
    {
        overrideController["Spell_Cast"] = spell.castAnimation.clip;
        animator.speed = spell.castAnimation.animationSpeed;

        animator.CrossFadeInFixedTime(
            "Spell_Cast",
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.combatLayer
        );
    }

    public void OverrideConsume(AnimationInfoSO animation)
    {
        overrideController["Consume"] = animation.clip;
        animator.speed = animation.animationSpeed;

        animator.CrossFadeInFixedTime(
            "Consume",
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.interractionLayer
        );
    }

    /// <summary>Заменяет клип покоя; пустой клип возвращает исходный. Меняет контроллер, поэтому у персонажа должна быть его собственная копия.</summary>
    public void OverrideIdle(AnimationClip clip, bool isStanding)
    {
        if (defaultIdleClip == null) defaultIdleClip = overrideController[IdleClipName];

        IsStanding = isStanding;
        overrideController[IdleClipName] = clip != null ? clip : defaultIdleClip;
    }

    private void CacheArmedBaseClip()
    {
        armedBaseClip = null;
        if (overrideController == null) return;

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(overrideController.overridesCount);
        overrideController.GetOverrides(overrides);
        foreach (var entry in overrides)
        {
            if (entry.Key == null || entry.Key.name != ArmedClipName) continue;
            armedBaseClip = entry.Key;
            return;
        }
    }

    public void OverrideArmed(IWeapon w)
    {
        AnimationClip idle = w.WeaponData().idleAnimation;
        // При пустой замене индексатор возвращает исходный клип, а не null.
        AnimationClip expected = idle != null ? idle : armedBaseClip;
        if (expected == null || overrideController[ArmedClipName] != expected)
            overrideController[ArmedClipName] = idle;

        if (idle == null) return;

        animator.CrossFadeInFixedTime(
            ArmedClipName,
            AnimatorParameters.transitionSpeed,
            AnimatorParameters.armedLayer
        );
    }

    #endregion

    #region Push Control

    public void PerformPush()
    {
        animator.CrossFade("Agressive Push", AnimatorParameters.transitionSpeed);
    }

    public void GetPushed(PushDirection dir)
    {
        if (dir == PushDirection.Forward)
        {
            animator.CrossFade("Get Pushed From Front", AnimatorParameters.transitionSpeed);
        }
        else
        {
            animator.CrossFade("Get Pushed From Back", AnimatorParameters.transitionSpeed);
        }
    }

    #endregion
}
