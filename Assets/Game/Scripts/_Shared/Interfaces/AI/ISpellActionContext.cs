public interface ISpellActionContext
{
    IAIMovement Motor { get; }
    IEmitter emitter { get; }
    ISpellInventory spellInventory { get; }
}
