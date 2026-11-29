using System.Collections.Generic;
using UnityEngine;

/// <summary>Отслеживает шаги в водоёме и запрашивает всплески у общего менеджера эффектов.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class WaterContact : MonoBehaviour
{
    [Header("Поверхность воды")]
    [SerializeField, Tooltip("Смещение уровня воды относительно позиции объекта вдоль его локальной оси Y, в метрах.")]
    private float surfaceOffset;
    [SerializeField, Min(0f), Tooltip("Допустимая высота точки шага над уровнем воды, в метрах.")]
    private float surfaceTolerance = 0.03f;
    [SerializeField, Min(0f), Tooltip("Подъём эффекта над поверхностью воды, в метрах.")]
    private float splashOffset = 0.01f;
    [SerializeField, Min(0f), Tooltip("Минимальное перемещение между шагами для воспроизведения всплеска, в метрах.")]
    private float minimumStepDistance = 0.02f;

    private sealed class ProviderContact
    {
        public int ColliderCount;
        public Vector3 LastStepPosition;
    }

    private readonly Dictionary<Collider, IFootstepProvider> contacts = new();
    private readonly Dictionary<IFootstepProvider, ProviderContact> providers = new();
    private readonly List<Collider> staleContacts = new();
    private BoxCollider waterTrigger;

    private void Awake()
    {
        waterTrigger = GetComponent<BoxCollider>();

        // NavMesh-персонажи без Rigidbody тоже должны вызывать события триггера.
        // Подстраховка нужна для ранее созданных водоёмов без обязательного компонента.
        if (!TryGetComponent<Rigidbody>(out var body))
            body = gameObject.AddComponent<Rigidbody>();

        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnTriggerEnter(Collider other) => RegisterContact(other);

    // Восстанавливает контакты после включения водоёма или провайдера внутри триггера.
    private void OnTriggerStay(Collider other) => RegisterContact(other);

    private void RegisterContact(Collider other)
    {
        if (!isActiveAndEnabled || !waterTrigger.enabled || contacts.ContainsKey(other)) return;

        var provider = other.GetComponentInParent<IFootstepProvider>();
        if (provider == null) return;

        contacts.Add(other, provider);
        if (!providers.TryGetValue(provider, out var contact))
        {
            var owner = (Component)provider;
            contact = new ProviderContact { LastStepPosition = owner.transform.position };
            providers.Add(provider, contact);
            provider.FootstepOccurred += OnFootstep;
        }

        contact.ColliderCount++;
    }

    private void OnTriggerExit(Collider other) => RemoveContact(other);

    private void RemoveContact(Collider other)
    {
        if (!contacts.TryGetValue(other, out var provider)) return;

        contacts.Remove(other);
        var contact = providers[provider];
        contact.ColliderCount--;
        if (contact.ColliderCount > 0) return;

        provider.FootstepOccurred -= OnFootstep;
        providers.Remove(provider);
    }

    private void FixedUpdate()
    {
        if (contacts.Count == 0) return;
        if (!waterTrigger.enabled)
        {
            ClearContacts();
            return;
        }

        // Отключение или уничтожение коллайдера может не прислать OnTriggerExit.
        staleContacts.Clear();
        Bounds waterBounds = waterTrigger.bounds;
        foreach (var pair in contacts)
        {
            Collider other = pair.Key;
            if (other == null || !other.enabled || !other.gameObject.activeInHierarchy
                || !waterBounds.Intersects(other.bounds))
                staleContacts.Add(other);
        }

        foreach (var other in staleContacts)
            RemoveContact(other);
    }

    private void OnFootstep(IFootstepProvider provider, Vector3 position)
    {
        if (!isActiveAndEnabled || !waterTrigger.enabled
            || !providers.TryGetValue(provider, out var contact)) return;

        Vector3 normal = transform.up;
        Vector3 displacement = Vector3.ProjectOnPlane(position - contact.LastStepPosition, normal);
        contact.LastStepPosition = position;
        if (displacement.sqrMagnitude < minimumStepDistance * minimumStepDistance) return;

        Vector3 surfaceOrigin = transform.position + normal * surfaceOffset;
        float height = Vector3.Dot(position - surfaceOrigin, normal);
        if (height > surfaceTolerance) return;

        Vector3 surfacePosition = position - normal * height;
        if (waterTrigger.ClosestPoint(surfacePosition) != surfacePosition) return;

        VFXManager.EnvironmentEffectRequested?.Invoke(
            EnvironmentVFXType.WaterSplash, surfacePosition + normal * splashOffset, normal);
    }

    private void OnDisable()
    {
        ClearContacts();
    }

    private void ClearContacts()
    {
        foreach (var provider in providers.Keys)
            provider.FootstepOccurred -= OnFootstep;

        contacts.Clear();
        providers.Clear();
        staleContacts.Clear();
    }
}
