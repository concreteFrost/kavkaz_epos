public interface IConsumptionAnimation
{
    AnimationInfoSO ConsumptionAnimation { get; }
    void Consume();
    void EndConsume();
}
