using UnityEngine;

/// <summary>Единый выбор заклинания фазы для боя и сохранённого отдельного состояния ожидания.</summary>
public static class EnemyPhaseSpellSelector
{
    public static EnemyPhaseSpell Select(EnemyPhaseProfileSO phase, float distance, bool allowMelee)
    {
        if (phase == null) return null;
        float total = 0f;
        EnemyPhaseSpell last = null;
        foreach (var entry in phase.spells)
        {
            if (!CanSelect(entry, distance)) continue;
            total += Mathf.Clamp01(entry.usageChance);
            last = entry;
        }
        if (total <= 0f) return null;
        float choice = Random.value * (allowMelee ? Mathf.Max(1f, total) : total);
        if (allowMelee && total < 1f && choice >= total) return null;
        foreach (var entry in phase.spells)
        {
            if (!CanSelect(entry, distance)) continue;
            choice -= Mathf.Clamp01(entry.usageChance);
            if (choice < 0f) return entry;
        }
        return last;
    }

    private static bool CanSelect(EnemyPhaseSpell entry, float distance) =>
        entry != null && entry.spell != null && entry.usageChance > 0f && entry.IsInRange(distance);
}
