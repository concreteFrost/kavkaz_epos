using UnityEngine;

public class ProbeSweepCollider : DynamicDamageCollider
{
    public Collider[] intersections = new Collider[0];
    public int sweepCalls;
    public bool interruptOnDamage;

    protected override Collider[] SweepColliders(Vector3 origin, Vector3 direction, float distance)
    {
        sweepCalls++;
        return intersections;
    }

    protected override void ApplyDamage(IDamagable target, DamageData data)
    {
        base.ApplyDamage(target, data);
        if (interruptOnDamage) attackInterrupted = true;
    }
}
