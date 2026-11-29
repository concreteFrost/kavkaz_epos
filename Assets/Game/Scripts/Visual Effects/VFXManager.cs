using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnvironmentVFXType
{
    [InspectorName("Всплеск воды")]
    WaterSplash
}

[Serializable]
public class ImpactPool
{
    public DamagableSurfaceSO impactVFXSo;
    public ParticleSystem prefab;

    [HideInInspector]
    public List<ParticleSystem> instances = new();
}

[Serializable]
public class EnvironmentVFXPool
{
    [Tooltip("Тип эффекта, который запрашивают объекты окружения.")]
    public EnvironmentVFXType effect;
    [Tooltip("Одноразовый эффект с выключенным автозапуском. Локальная ось Y направлена вверх.")]
    public ParticleSystem prefab;
    [Min(1), Tooltip("Количество заранее созданных экземпляров. При занятости всего пула новый эффект пропускается.")]
    public int size = 8;

    [NonSerialized]
    public ParticleSystem[] instances;
}

/// <summary>Выбирает и воспроизводит боевые эффекты и эффекты окружения из отдельных пулов.</summary>
public class VFXManager : MonoBehaviour
{
    // Имя поля сохранено для существующих переопределений в префабах.
    [SerializeField, InspectorName("Боевые эффекты")]
    private List<ImpactPool> pools = new();
    [SerializeField, InspectorName("Эффекты окружения")]
    private List<EnvironmentVFXPool> environmentPools = new();

    private readonly Dictionary<DamagableSurfaceSO, ImpactPool> combatPoolLookup = new();
    private readonly Dictionary<EnvironmentVFXType, EnvironmentVFXPool> environmentPoolLookup = new();

    public static Action<DamagableSurfaceSO, Vector3, Vector3> ImpactResolved;
    public static Action<EnvironmentVFXType, Vector3, Vector3> EnvironmentEffectRequested;

    private void OnEnable()
    {
        ImpactResolved += PlayImpact;
        EnvironmentEffectRequested += PlayEnvironmentEffect;
    }

    private void OnDisable()
    {
        ImpactResolved -= PlayImpact;
        EnvironmentEffectRequested -= PlayEnvironmentEffect;

        foreach (var pool in environmentPools)
        {
            if (pool.instances == null) continue;
            foreach (var particle in pool.instances)
                if (particle != null)
                    particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Awake()
    {
        foreach (var pool in pools)
        {
            if (!combatPoolLookup.ContainsKey(pool.impactVFXSo))
                combatPoolLookup.Add(pool.impactVFXSo, pool);
        }

        foreach (var pool in environmentPools)
        {
            if (pool.prefab == null || environmentPoolLookup.ContainsKey(pool.effect))
            {
                Debug.LogError("Проверьте префаб и уникальность типа эффекта окружения в VFXManager.", this);
                continue;
            }

            pool.instances = new ParticleSystem[pool.size];
            for (int i = 0; i < pool.instances.Length; i++)
            {
                var particle = Instantiate(pool.prefab, transform.position, Quaternion.identity);
                particle.transform.SetParent(transform, true);
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                pool.instances[i] = particle;
            }
            environmentPoolLookup.Add(pool.effect, pool);
        }
    }

    /// <summary>Воспроизводит боевой эффект по типу повреждаемой поверхности.</summary>
    public void PlayImpact(DamagableSurfaceSO impactVFX, Vector3 position, Vector3 normal)
    {
        if (impactVFX == null) return;

        var particle = GetImpactParticle(impactVFX, position, normal);
        if (particle != null)
            particle.Play(true);
    }

    /// <summary>Воспроизводит эффект окружения, если в его пуле есть свободный экземпляр.</summary>
    public void PlayEnvironmentEffect(EnvironmentVFXType effect, Vector3 position, Vector3 normal)
    {
        if (!environmentPoolLookup.TryGetValue(effect, out var pool)) return;

        foreach (var particle in pool.instances)
        {
            if (particle == null || particle.IsAlive(true)) continue;

            particle.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, normal));
            particle.Play(true);
            return;
        }
    }

    private ParticleSystem GetImpactParticle(DamagableSurfaceSO impactVFX, Vector3 position, Vector3 normal)
    {
        if (!combatPoolLookup.TryGetValue(impactVFX, out var pool))
        {
            Debug.LogWarning($"Не настроен пул боевого эффекта для {impactVFX}.", this);
            return null;
        }

        foreach (var particle in pool.instances)
        {
            if (particle.IsAlive(true)) continue;

            particle.transform.SetPositionAndRotation(position, Quaternion.LookRotation(normal));
            return particle;
        }

        var newParticle = Instantiate(pool.prefab, position, Quaternion.LookRotation(normal), transform);
        pool.instances.Add(newParticle);
        return newParticle;
    }
}
