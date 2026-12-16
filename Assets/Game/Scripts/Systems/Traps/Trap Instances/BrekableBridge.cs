using System.Collections;
using System.Linq;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.AI;

public class BrekableBridge : BaseTrap
{
    Rigidbody[] rbs;
    BoxCollider[] colliders;

    NavMeshObstacle carve;

    [SerializeField] private float knockoutRadius = 1f;

    [Tooltip("Задержка перед обрушением моста после срабатывания ловушки.")]
    [SerializeField, Min(0f)] private float activationDelay = 0.4f;

    [Tooltip("Начальная скорость досок вниз при обрушении.")]
    [SerializeField, Min(0f)] private float downwardImpulse = 1f;

    [Tooltip("Сила случайного вращения досок при обрушении.")]
    [SerializeField, Min(0f)] private float rotationImpulse = 1.5f;

    private EventInstance breakEventInstance;

    [SerializeField] EventReference ev_break;
    [SerializeField] ParticleSystem dustParticles;

    Vector3[] defaultDeckPositions;
    Quaternion[] defaultDeckRotations;
    private Coroutine activationCoroutine;

    public override bool CanActivateOnEnemies() => true;

    public override void Deactivate()
    {
        CancelPendingActivation();
        wasActivated = false;

        ToggleRbs(false);

        if (colliders != null)
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].transform.SetPositionAndRotation(defaultDeckPositions[i], defaultDeckRotations[i]);
            }

        ToggleDecks(true);

        if (carve != null)
            carve.enabled = false;

        if (dustParticles.isPlaying)
        {
            dustParticles.Stop();
        }
    }

    public override void ResetState()
    {
        base.ResetState();
        if (colliders != null)
            Deactivate();
    }

    private void OnDisable()
    {
        if (activationCoroutine == null) return;

        CancelPendingActivation();
        wasActivated = false;
    }

    private void CancelPendingActivation()
    {
        if (activationCoroutine == null) return;

        StopCoroutine(activationCoroutine);
        activationCoroutine = null;
    }

    public override void Init()
    {
        base.Init();

        carve = GetComponentInChildren<NavMeshObstacle>();
        carve.enabled = false;

        colliders = GetComponentsInChildren<BoxCollider>().Where(c => !c.isTrigger).ToArray();
        ToggleDecks(true);

        rbs = colliders.Select(c => c.attachedRigidbody)
            .Where(r => r != null && r.GetComponent<TrapActivator>() == null).Distinct().ToArray();
        ToggleRbs(false);


        defaultDeckPositions = colliders.Select((x) => x.transform.position).ToArray();
        defaultDeckRotations = colliders.Select((x) => x.transform.rotation).ToArray();

    }

    private void CheckNpcs()
    {
        var cols = Physics.OverlapBox(transform.position, Vector3.one * knockoutRadius, Quaternion.identity);

        foreach (var col in cols)
        {
            var target = col.GetComponentInParent<IDamagable>();

            if (target == null || target.CharacterType != CharacterType.Enemy || target.IsDead || target.IsKnockedOut)
                continue;

            target.PerformKnockout(transform.position, 0);
        }
    }

    public override void Activate()
    {
        if (wasActivated || wasDestroyed) return;

        base.Activate();
        dustParticles.Play();

        breakEventInstance = AudioEventPlayer.Play3D(ev_break, gameObject, "QuakeState", 0);
        activationCoroutine = StartCoroutine(ActivateAfterDelay());
    }

    private IEnumerator ActivateAfterDelay()
    {
        yield return new WaitForSeconds(activationDelay);
        breakEventInstance.setParameterByName("QuakeState", 1);
        activationCoroutine = null;

        if (!wasActivated || wasDestroyed) yield break;

        ToggleDecks(false);
        ToggleRbs(true);

        foreach (var body in rbs)
        {
            body.AddForce(Vector3.down * downwardImpulse, ForceMode.VelocityChange);
            body.AddTorque(Random.insideUnitSphere * rotationImpulse, ForceMode.VelocityChange);
        }

        CheckNpcs();

        carve.enabled = true;
    }

    private void ToggleDecks(bool isActive)
    {
        if (colliders == null) return;

        foreach (var c in colliders)
        {
            c.enabled = isActive;

        }
    }

    private void ToggleRbs(bool isActive)
    {
        if (rbs == null) return;

        foreach (var r in rbs)
        {
            if (!isActive && !r.isKinematic)
            {
                r.linearVelocity = Vector3.zero;
                r.angularVelocity = Vector3.zero;
            }

            r.isKinematic = !isActive;
            r.useGravity = isActive;
        }
    }
}
