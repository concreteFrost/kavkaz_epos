public interface ISpellInventory
{
    SpellData CurrentItem { get; }
    bool TrySelectRandomSpell();
    void TopUpCurrentItem(int quantity);
}
