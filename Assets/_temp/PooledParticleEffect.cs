using System;
using System.Collections;
using UnityEngine;

/// <summary>Воспроизводит частицы один раз, очищает их при повторном использовании и возвращает эффект в пул.</summary>
[DisallowMultipleComponent]
public sealed class PooledParticleEffect : MonoBehaviour
{
    private ParticleSystem[] systems;
    private ProjectilePoolManager pool;

    public void PrepareForSpawn(ProjectilePoolManager pool)
    {
        this.pool = pool;
        if (systems == null)
            systems = GetComponentsInChildren<ParticleSystem>(true);
        if (systems.Length == 0)
            throw new InvalidOperationException("Префаб эффекта должен содержать ParticleSystem: " + name);
        foreach (var system in systems)
        {
            var main = system.main;
            // Удалением и отключением экземпляра управляет пул, а не настройки исходного префаба.
            main.stopAction = ParticleSystemStopAction.None;
            main.playOnAwake = false;
            main.loop = false;
        }
        ResetForPool();
    }

    public void Play()
    {
        foreach (var system in systems)
            if (system.gameObject.activeInHierarchy) system.Play(false);
        StartCoroutine(ReturnWhenFinished());
    }

    public void ResetForPool()
    {
        StopAllCoroutines();
        if (systems == null) return;
        foreach (var system in systems)
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private IEnumerator ReturnWhenFinished()
    {
        do
        {
            yield return null;
        }
        while (IsAlive());
        pool.Return(gameObject);
    }

    private bool IsAlive()
    {
        foreach (var system in systems)
            if (system.gameObject.activeInHierarchy && system.IsAlive(false)) return true;
        return false;
    }

    private void OnDisable() => ResetForPool();
}
