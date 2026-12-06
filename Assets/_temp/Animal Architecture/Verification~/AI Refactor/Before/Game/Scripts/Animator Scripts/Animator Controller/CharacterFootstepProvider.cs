using System;
using UnityEngine;

/// <summary>Передаёт шаги контроллера анимации через компонент персонажа, доступный триггерам.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Effects/Character Footstep Provider")]
public sealed class CharacterFootstepProvider : MonoBehaviour, IFootstepProvider
{
    public event Action<IFootstepProvider, Vector3> FootstepOccurred;

    private IFootstepProvider source;

    /// <summary>Подключает источник шагов, предварительно снимая подписку с предыдущего.</summary>
    public void Init(IFootstepProvider source)
    {
        Unsubscribe();
        this.source = source;

        if (isActiveAndEnabled)
            Subscribe();
    }

    private void OnEnable() => Subscribe();

    private void OnDisable() => Unsubscribe();

    /// <summary>Принимает событие касания лапы из анимации животного.</summary>
    public void NotifyFootstep()
    {
        if (isActiveAndEnabled)
            FootstepOccurred?.Invoke(this, transform.position);
    }

    private void Subscribe()
    {
        if (source != null)
            source.FootstepOccurred += OnFootstep;
    }

    private void Unsubscribe()
    {
        if (source != null)
            source.FootstepOccurred -= OnFootstep;
    }

    private void OnFootstep(IFootstepProvider sender, Vector3 position)
    {
        FootstepOccurred?.Invoke(this, position);
    }
}
