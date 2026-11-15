using System.Collections.Generic;
using UnityEngine;

public sealed class AnimalAnimatorController : MonoBehaviour
{
    private const string SpeedParameter = "Speed";
    private const string SpecialActionState = "Locomotion.Special Action.Special_Action";
    private const string SpecialActionClip = "Special_Action";

    /// <summary>Возвращает полный путь к состоянию специального действия в Animator.</summary>
    public string GetSpecialActionName() => SpecialActionState;

    public bool isSpecialActionInProgress;
    private static readonly int SpeedParameterHash = Animator.StringToHash(SpeedParameter);

    private Animator animator;
    private AnimalMotor motor;
    private bool canAnimate;
    private List<KeyValuePair<AnimationClip, AnimationClip>> clipOverrides;


    /// <summary>Связывает аниматор с мотором, проверяет параметр скорости и передаёт управление перемещением навигации.</summary>
    public void Init(Animator animator, AnimalMotor motor)
    {
        this.animator = animator;
        this.motor = motor;

        canAnimate = true;
        isSpecialActionInProgress = false;

        animator.applyRootMotion = false;
    }

    /// <summary>Передаёт фактическую скорость животного в активный аниматор после обновления поведения.</summary>
    private void LateUpdate()
    {
        if (canAnimate && animator != null && animator.isActiveAndEnabled)
            animator.SetFloat(SpeedParameterHash, motor.Speed);
    }

    /// <summary>Плавно переключает Animator на указанное состояние.</summary>
    public void PlayClipCrossFade(string name)
    {
        if (name == SpecialActionState && !HasSpecialActionOverride()) return;

        animator.CrossFade(name, AnimatorParameters.transitionSpeed);
    }

    /// <summary>Проверяет, что в текущем контроллере для специального действия назначена замена.</summary>
    private bool HasSpecialActionOverride()
    {
        if (animator.runtimeAnimatorController is not AnimatorOverrideController overrides) return false;

        clipOverrides ??= new List<KeyValuePair<AnimationClip, AnimationClip>>(overrides.overridesCount);
        overrides.GetOverrides(clipOverrides);

        foreach (var pair in clipOverrides)
        {
            if (pair.Key.name == SpecialActionClip)
                return pair.Value != null && pair.Value != pair.Key;
        }

        return false;
    }

}
