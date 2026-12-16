using UnityEngine;

public class CharacterSpellInventory : BaseInventory<SpellData>, ISpellInventory
{
    /// <summary>Показывает наличие заклинаний с положительным количеством.</summary>
    public bool HasAvailableSpells => items.Exists(spell => spell != null && spell.itemSO != null && spell.quantity > 0);
    public void Init() => BaseInit();
    private void Start() => Notify();

    public override void UseItem(SpellData data)
    {
        if (data == null) return;
        data.quantity--;
        if (data.quantity <= 0) { RemoveFromInventory(data); return; }
        Notify();
    }

    /// <summary>Выбирает случайное доступное заклинание без боевых весов. Боевые шансы принадлежат фазам.</summary>
    public bool TrySelectRandomSpell()
    {
        int count = 0;
        foreach (var spell in items)
            if (spell != null && spell.itemSO != null && spell.quantity > 0) count++;
        if (count == 0) return false;
        int selected = Random.Range(0, count);
        foreach (var spell in items)
        {
            if (spell == null || spell.itemSO == null || spell.quantity <= 0 || selected-- > 0) continue;
            quickSlots[currentIndex] = spell;
            Notify();
            return true;
        }
        return false;
    }

    /// <summary>Выбирает конкретное заклинание и добавляет отсутствующее в инвентарь.</summary>
    public void SelectSpell(SpellProjectileSO spell)
    {
        if (spell == null) return;
        var data = items.Find(item => item != null && item.itemSO == spell);
        if (data == null)
        {
            data = new SpellData { itemSO = spell };
            AddItemToInventory(data);
        }
        quickSlots[currentIndex] = data;
        Notify();
    }

    public void AddAllItemsOnStart()
    {
        foreach (var item in Resources.LoadAll<SpellProjectileSO>("Items/Spells/"))
        {
            var data = new SpellData { itemSO = item, quantity = 20 };
            AddItemToInventory(data);
            AddToQuickAccess(data);
        }
    }
}