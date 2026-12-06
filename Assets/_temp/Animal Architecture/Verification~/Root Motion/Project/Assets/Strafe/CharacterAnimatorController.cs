using UnityEngine;

public class CharacterAnimatorController : ICharacterAnimator
{
    protected Animator animator;

    public void PlayClipCrossFade(string name, float transition, int layer) => animator.CrossFade(name, transition, layer);
    public void SetBool(int parameter, bool value) => animator.SetBool(parameter, value);

    public Animator Animator() => animator;

    public void Init(Animator animator)
    {
        this.animator = animator;
    }

    public void PlayClipCrossFade(string name)
    {
        animator.CrossFade(name, AnimatorParameters.transitionSpeed);
    }

    public void PlayClipImmidiate(string name)
    {
        animator.Play(name);
    }
}
