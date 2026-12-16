using System.Collections.Generic;
using UnityEngine;

/// <summary>Обнаруживает пересечения области и поражает каждую цель один раз за окно урона.</summary>
[DisallowMultipleComponent]
public sealed class StaticDamageCollider : BaseDamageCollider
{
    private readonly HashSet<IDamagable> hitTargets = new();

    private void OnTriggerEnter(Collider other) => HandleAreaCollision(other);
    private void OnTriggerStay(Collider other) => HandleAreaCollision(other);

    private void HandleAreaCollision(Collider other)
    {
        if (!isActiveAndEnabled || attackSource == null || !damageCollider.enabled || attackInterrupted) return;
        HandleCollision(other);
    }

    protected override void ClearHits() => hitTargets.Clear();
    protected override bool TryRegisterHit(Collider other, IDamagable target)
    {
        return !target.IsDead && hitTargets.Add(target);
    }
}
