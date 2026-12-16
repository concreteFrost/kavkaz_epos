public interface ISpellInventory
{
    SpellData CurrentItem { get; }
    bool HasAvailableSpells { get; }
    void SelectSpell(SpellProjectileSO spell);
    bool TrySelectRandomSpell();
    void TopUpCurrentItem(int quantity);
}
