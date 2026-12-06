using UnityEngine;

public class StrafeDamage : MonoBehaviour, IDamagable
{
    public bool IsDamaged { get; set; }
    public bool IsKnockedOut { get; set; }
    public bool IsDead { get; set; }
    public bool CanPlayDamagedAnimation { get; set; }
    public Collider DamageCollider() => GetComponent<Collider>();
    public Transform GetOrigin() => transform;
    public Transform GetAimTransform() => transform;
}

public class CharacterStatsController
{
    public StrafeSpeedModel Speed = new StrafeSpeedModel();
}
public class StrafeSpeedModel
{
    public float WalkSpeed = 2.3f, RunSpeed = 7f, StrafeSpeed = 2f;
}
