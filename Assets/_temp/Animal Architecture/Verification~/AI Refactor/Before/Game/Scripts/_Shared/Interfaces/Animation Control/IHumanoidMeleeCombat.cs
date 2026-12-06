public interface IHumanoidMeleeCombat : IMeleeCombat
{
    bool IsWeaponed { get; set; }
    bool IsShieldRaised { get; set; }
    void PerformBlock();
    void CancelBlock();
}
