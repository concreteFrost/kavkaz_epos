public interface IEnemyCombatContext : IEnemyCombatStateContext
{
    IEmitter emitter { get; }
    ISpellInventory spellInventory { get; }
    IDamagable damageController { get; }
}
