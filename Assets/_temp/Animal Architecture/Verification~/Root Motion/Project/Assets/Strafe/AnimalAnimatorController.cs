using System.Collections.Generic;
using UnityEngine;

public sealed class AnimalAnimatorController : MonoBehaviour, ICharacterAnimator, ISpecialActionAnimator, IAnimationLayerController
{
    private const string SpeedParameter = "Speed";
    private const string DamageState = "Hit";
    private const string DamageLayer = "Damage";
    private const string EmptyDamageState = "Empty";

    [SerializeField, Tooltip("Состояние смерти в Animator. Оставьте пустым, если оно ещё не настроено.")]
    private string deathState;

    [SerializeField, Min(0f), Tooltip("Время сглаживания скорости в Animator, в секундах. Смягчает переходы между покоем, ходьбой и бегом.")]
    private float animationSmooth = 0.2f;

    private int damageLayer;
    private int combatLayer;
    private AnimatorOverrideController combatOverrides;
    private const string AttackState = "Attack";
    private const string EmptyCombatState = "Empty";
    private const string SpecialActionState = "Locomotion.Special Action.Special_Action";
    private const string SpecialActionClip = "Special_Action";

    /// <summary>Возвращает полный путь к состоянию специального действия в Animator.</summary>
    public string GetSpecialActionName() => SpecialActionState;

    public bool isSpecialActionInProgress;
    public bool IsSpecialActionInProgress { get => isSpecialActionInProgress; set => isSpecialActionInProgress = value; }

    public bool TryPlaySpecialAction()
    {
        if (!HasSpecialActionOverride()) return false;
        controller.PlayClipCrossFade(SpecialActionState);
        return true;
    }

    public void PlayClipImmidiate(string name) => controller.PlayClipImmidiate(name);
    private static readonly int SpeedParameterHash = UnityEngine.Animator.StringToHash(SpeedParameter);

    private Animator animator;
    private CharacterAnimatorController controller = new CharacterAnimatorController();

    public CharacterAnimatorController Controller() => controller;
    public void PlayClipCrossFade(string name, float transition, int layer) => controller.PlayClipCrossFade(name, transition, layer);
    public void SetBool(int parameter, bool value) => controller.SetBool(parameter, value);
    public Animator Animator() => animator;
    private AnimalMotor motor;
    private bool canAnimate;
    private bool hasStrafeParameters;
    private List<KeyValuePair<AnimationClip, AnimationClip>> clipOverrides;


    /// <summary>Связывает аниматор с мотором и отключает перемещение из анимации.</summary>
    public void Init(Animator animator, AnimalMotor motor)
    {
        this.animator = animator;
        this.motor = motor;
        controller.Init(animator);
        damageLayer = animator.GetLayerIndex(DamageLayer);
        FinishDamage();
        hasStrafeParameters = false;
        bool hasHorizontal = false;
        bool hasStrafing = false;
        foreach (var parameter in animator.parameters)
        {
            if (parameter.nameHash == AnimatorParameters.InputHorizontal && parameter.type == AnimatorControllerParameterType.Float)
                hasHorizontal = true;
            if (parameter.nameHash == AnimatorParameters.IsStrafing && parameter.type == AnimatorControllerParameterType.Bool)
                hasStrafing = true;
        }
        hasStrafeParameters = hasHorizontal && hasStrafing;

        canAnimate = true;
        isSpecialActionInProgress = false;

        animator.applyRootMotion = false;
    }

    /// <summary>Передаёт сглаженную нормализованную скорость животного в активный аниматор.</summary>
    private void LateUpdate()
    {
        if (canAnimate && animator != null && animator.isActiveAndEnabled)
        {
            animator.SetFloat(SpeedParameterHash, motor.InputMagnitude, animationSmooth, Time.deltaTime);
            if (!hasStrafeParameters) return;
            animator.SetBool(AnimatorParameters.IsStrafing, motor.IsStrafing);
            animator.SetFloat(AnimatorParameters.InputHorizontal, motor.StrafeInput, animationSmooth, Time.deltaTime);
        }
    }

    /// <summary>Плавно переключает Animator на указанное состояние.</summary>
    public void PlayClipCrossFade(string name)
    {
        if (name == SpecialActionState && !HasSpecialActionOverride()) return;

        controller.PlayClipCrossFade(name);
    }

    public bool TryPlayDamage(out string stateName, out int layer)
    {
        stateName = DamageState;
        layer = damageLayer;
        if (layer < 0 || !animator.HasState(layer, UnityEngine.Animator.StringToHash(stateName))) return false;
        if (!HasClipOverride(DamageState)) return false;

        animator.SetLayerWeight(layer, 1f);
        animator.CrossFade(stateName, AnimatorParameters.transitionSpeed, layer);
        return true;
    }

    public void FinishDamage()
    {
        if (damageLayer >= 0)
            animator.SetLayerWeight(damageLayer, 0f);
    }

    public void PlayDeath()
    {
        if (string.IsNullOrEmpty(deathState) || !animator.HasState(AnimatorParameters.motionLayer, UnityEngine.Animator.StringToHash(deathState))) return;

        if (damageLayer >= 0)
            animator.Play(EmptyDamageState, damageLayer);
        FinishDamage();
        isSpecialActionInProgress = false;
        controller.PlayClipCrossFade(deathState);
    }

    public void InitCombat()
    {
        combatLayer = animator.GetLayerIndex("Combat");
        var source = animator.runtimeAnimatorController as AnimatorOverrideController;
        combatOverrides = new AnimatorOverrideController(source != null ? source.runtimeAnimatorController : animator.runtimeAnimatorController);
        if (source != null)
        {
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(source.overridesCount);
            source.GetOverrides(overrides);
            combatOverrides.ApplyOverrides(overrides);
        }
        animator.runtimeAnimatorController = combatOverrides;
        animator.SetLayerWeight(combatLayer, 0f);
    }

    public bool PlayAttack(WeaponAttack attack)
    {
        if (combatLayer < 0 || !animator.HasState(combatLayer, UnityEngine.Animator.StringToHash(AttackState))) return false;

        combatOverrides[AttackState] = attack.animationInfo.clip;
        animator.SetLayerWeight(combatLayer, 1f);
        animator.speed = attack.animationInfo.animationSpeed;
        animator.CrossFadeInFixedTime(AttackState, AnimatorParameters.transitionSpeed, combatLayer, 0f);
        return true;
    }

    public void FinishLayer(int layer) => animator.SetLayerWeight(layer, 0f);

    public void FinishAttack()
    {
        animator.speed = 1f;
        if (combatOverrides != null && combatLayer >= 0)
            animator.SetLayerWeight(combatLayer, 0f);
    }

    public void CancelAttack()
    {
        FinishAttack();
        animator.applyRootMotion = false;
        if (combatOverrides != null && combatLayer >= 0)
            animator.CrossFadeInFixedTime(EmptyCombatState, AnimatorParameters.transitionSpeed, combatLayer);
    }

    private void OnDestroy()
    {
        if (combatOverrides != null) Destroy(combatOverrides);
    }

    /// <summary>Проверяет, что в текущем контроллере для специального действия назначена замена.</summary>
    private bool HasSpecialActionOverride() => HasClipOverride(SpecialActionClip);

    private bool HasClipOverride(string clipName)
    {
        if (animator.runtimeAnimatorController is not AnimatorOverrideController overrides) return false;

        clipOverrides ??= new List<KeyValuePair<AnimationClip, AnimationClip>>(overrides.overridesCount);
        overrides.GetOverrides(clipOverrides);

        foreach (var pair in clipOverrides)
        {
            if (pair.Key.name == clipName)
                return pair.Value != null && pair.Value != pair.Key;
        }

        return false;
    }

}
