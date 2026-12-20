public interface ISpellAnimationEmitter : IEmitter
{
    AnimationInfoSO CastAnimation { get; }
    float StaminaPenalty { get; }

    /// <summary>Каст можно прервать (например, доджем): снаряд уже выпущен.</summary>
    bool CanCancelCast { get; set; }
}
