using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

/// <summary>Обнаруживает попадания вдоль траектории движения оружия или снаряда.</summary>
[MovedFrom(true, sourceNamespace: null, sourceAssembly: "Assembly-CSharp", sourceClassName: "DamageCollider")]
public class DynamicDamageCollider : BaseDamageCollider
{
    protected readonly HashSet<Collider> hitColliders = new();
    private Vector3 lastPosition;

    public override void EnableCollider(DamageData damageData, List<CharacterType> targetsToIgnore,
        IAttackSource attackSource, AttackOrigin? attackOrigin = null)
    {
        base.EnableCollider(damageData, targetsToIgnore, attackSource, attackOrigin);
        lastPosition = transform.position;
    }

    public override void DisableCollider()
    {
        base.DisableCollider();
        lastPosition = transform.position;
    }

    private void FixedUpdate()
    {
        if (!damageCollider.enabled || attackInterrupted) return;
        Vector3 moveDir = transform.position - lastPosition;
        float moveDist = moveDir.magnitude;
        if (moveDist > 0f)
        {
            Collider[] hits = SweepColliders(lastPosition, moveDir.normalized, moveDist);
            foreach (var col in hits)
            {
                HandleCollision(col);
                if (attackInterrupted) break;
            }
        }
        lastPosition = transform.position;
    }

    protected override void ClearHits() => hitColliders.Clear();
    protected override bool TryRegisterHit(Collider other, IDamagable target) => hitColliders.Add(other);
    protected override void HandleEnvironmentHit() => isAttackRegistered = true;

    protected virtual Collider[] SweepColliders(Vector3 origin, Vector3 direction, float distance)
    {
        if (damageCollider == null) return System.Array.Empty<Collider>();
        switch (damageCollider)
        {
            case BoxCollider box:
                Vector3 halfExtents = Vector3.Scale(box.size * 0.5f, transform.lossyScale);
                return Physics.BoxCastAll(origin + box.center, halfExtents, direction, transform.rotation, distance).ConvertHitsToColliders();
            case SphereCollider sphere:
                float radius = sphere.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
                return Physics.SphereCastAll(origin + sphere.center, radius, direction, distance).ConvertHitsToColliders();
            case CapsuleCollider capsule:
                Vector3 up = Vector3.up;
                switch (capsule.direction)
                {
                    case 0: up = transform.right; break;
                    case 1: up = transform.up; break;
                    case 2: up = transform.forward; break;
                }
                Vector3 point1 = origin + capsule.center + up * (capsule.height / 2 - capsule.radius);
                Vector3 point2 = origin + capsule.center - up * (capsule.height / 2 - capsule.radius);
                float capRadius = capsule.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
                return Physics.CapsuleCastAll(point1, point2, capRadius, direction, distance).ConvertHitsToColliders();
            default:
                Debug.LogWarning("Unsupported collider type: " + damageCollider.GetType());
                return System.Array.Empty<Collider>();
        }
    }
}

public static class ColliderExtensions
{
    public static Collider[] ConvertHitsToColliders(this RaycastHit[] hits)
    {
        var cols = new Collider[hits.Length];
        for (int i = 0; i < hits.Length; i++) cols[i] = hits[i].collider;
        return cols;
    }
}
