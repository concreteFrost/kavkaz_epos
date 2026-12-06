using UnityEngine;

public interface ICharacterAnimator
{
    Animator Animator();
    void PlayClipCrossFade(string name, float transition, int layer);
    void SetBool(int parameter, bool value);
    void PlayClipCrossFade(string name);
    void PlayClipImmidiate(string name);
}
