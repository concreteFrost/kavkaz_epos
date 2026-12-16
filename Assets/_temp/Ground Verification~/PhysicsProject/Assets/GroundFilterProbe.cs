using UnityEngine;
public class GroundFilterProbe : DamageCollider { public void Hit(Collider collider) => HandleCollision(collider); }
