using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class FireDamageSource : MonoBehaviour
{
    [SerializeField, Min(0f), Tooltip("Урон игроку за одно попадание огня.")]
    private float damage = 10f;

    [SerializeField, Min(0f), Tooltip("Интервал между попаданиями огня в секундах.")]
    private float damageInterval = 1f;

    private float nextDamageTime;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnEnable()
    {
        nextDamageTime = Time.time;
    }

    private void OnTriggerStay(Collider other)
    {
        if (!isActiveAndEnabled || Time.time < nextDamageTime || damage <= 0f) return;
        if (!other.TryGetComponent<IDamagable>(out var target) ||
            target.CharacterType != CharacterType.Player || target.IsDead) return;

        nextDamageTime = Time.time + damageInterval;
        target.TakeDamage(new DamageData { finalDamage = damage });
    }
}
