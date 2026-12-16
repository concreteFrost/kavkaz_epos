using UnityEngine;

/// <summary>Выполняет неподвижный площадной удар после предупреждения и возвращает объект в общий пул.</summary>
[DisallowMultipleComponent]
public sealed class DelayedAreaProjectile : Projectile
{
    private enum Stage { Inactive, Warning, Impact, Recovery }

    [SerializeField, Min(0f), Tooltip("Время предупреждения до включения урона, в секундах.")]
    private float warningDuration = 0.75f;
    [SerializeField, Min(0f), Tooltip("Длительность окна урона. При запуске ограничивается снизу одним шагом физики.")]
    private float damageDuration = 0.2f;
    [SerializeField, Min(0f), Tooltip("Время завершения визуального эффекта после отключения урона.")]
    private float recoveryDuration = 1f;

    [SerializeField, Min(2f), Tooltip("Радиус поражения цели.")]
    private float damageRadius = 3f;
    [SerializeField, Tooltip("Дочерний объект предупреждения. Необязателен для проверки механики.")]
    private GameObject warningEffect;
    [SerializeField, Tooltip("Дочерний объект удара. Необязателен для проверки механики.")]
    private GameObject impactEffect;

    private Stage stage;
    private float remainingTime;
    private Transform sourceTransform;
    private IDamagable sourceDamage;
    private ParticleSystem[] warningParticles;

    // Пул вызывает Init до активации объекта; корутины и эффекты здесь не запускаются.
    public override void Init(ProjectileData projectileData)
    {
        ResetForPool();
        data = projectileData;
        sourceTransform = data.source.Source();
        sourceDamage = sourceTransform.GetComponentInChildren<IDamagable>();
        damageCollider.Init();

        if (damageCollider.TryGetComponent<SphereCollider>(out var sphere))
            sphere.radius = damageRadius;

        if (warningEffect != null)
        {
            if (warningParticles == null)
                warningParticles = warningEffect.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var particles in warningParticles)
            {
                var main = particles.main;
                // Вся анимация PRE растягивается до момента удара, независимо от задержки.
                main.simulationSpeed = warningDuration > 0f ? main.duration / warningDuration : 1f;
            }
        }
        stage = Stage.Warning;
        remainingTime = warningDuration;

    }

    private void OnEnable()
    {
        if (stage != Stage.Warning) return;
        if (warningEffect != null) warningEffect.SetActive(true);
        audioEvent = data.ev_audio.IsNull ? default : AudioEventPlayer.Play3D(
            data.ev_audio, gameObject, "ProjectileState", 1f);
    }

    protected override void Update()
    {
        if (stage == Stage.Inactive) return;
        if (sourceTransform == null || !sourceTransform.gameObject.activeInHierarchy
            || (sourceDamage != null && sourceDamage.IsDead))
        {
            ProjectilePoolManager.Instance.Return(gameObject);
            return;
        }

        remainingTime -= Time.deltaTime;
        if (remainingTime > 0f) return;

        switch (stage)
        {
            case Stage.Warning:
                if (warningEffect != null) warningEffect.SetActive(false);
                if (impactEffect != null) impactEffect.SetActive(true);
                SetDestroyAudioState(true);
                damageCollider.EnableCollider(data.damageData, data.source.TargetsToIgnore, data.source);
                stage = Stage.Impact;
                remainingTime = Mathf.Max(damageDuration, Time.fixedDeltaTime);
                break;
            case Stage.Impact:
                damageCollider.DisableCollider();
                stage = Stage.Recovery;
                remainingTime = recoveryDuration;
                break;
            case Stage.Recovery:
                ProjectilePoolManager.Instance.Return(gameObject);
                break;
        }
    }

    public override void ResetForPool()
    {
        stage = Stage.Inactive;
        remainingTime = 0f;
        sourceTransform = null;
        sourceDamage = null;
        base.ResetForPool();
        if (warningEffect != null) warningEffect.SetActive(false);
        if (impactEffect != null) impactEffect.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        var sphere = GetComponent<SphereCollider>();
        if (sphere == null) return;
        Gizmos.color = stage == Stage.Impact ? Color.red : Color.yellow;
        Vector3 scale = transform.lossyScale;
        float radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        Gizmos.DrawWireSphere(transform.TransformPoint(sphere.center), radius);
    }
}
