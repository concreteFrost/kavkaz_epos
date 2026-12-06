public interface ISpellAnimationEmitter : IEmitter
{
    AnimationInfoSO CastAnimation { get; }
    float StaminaPenalty { get; }
}
