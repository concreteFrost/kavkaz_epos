using UnityEngine;

public class CharacterAnimatorController
{
    protected Animator animator;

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
