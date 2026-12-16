using System.Numerics;

public interface IBreakable
{
    float GetDurability();
    bool IsBreakdownEnabled { get; set; }
    bool IsBroken { get; }
    void SetBreakdownEnabled(bool isEnabled);

    public void ReduceDurability(float amount);

    public void IncreaseDurability(float amount);
}
