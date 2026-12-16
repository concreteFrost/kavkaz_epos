using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using FMODUnity;

public class RollingRock : MonoBehaviour, IAttackSource
{
    [SerializeField] private float stopVelocity = 0.1f;
    [SerializeField] private float stopAngularVelocity = 0.1f;
    private PhysicsMaterial rockMaterial;

    MeshRenderer mesh;
    BaseDamageCollider damageCollider;
    Collider col;

    [SerializeField] DamageData damageData;
    [SerializeField] List<CharacterType> targetsToIgnore;

    private Rigidbody rb;
    [SerializeField] private bool activated;

    Vector3 initialPos;
    private Quaternion initialRotation;

    private Coroutine hideCoroutine;
    private Coroutine activationCoroutine;

    [SerializeField] private EventReference ev_hit;

    #region IDamagable Contract
    public List<CharacterType> TargetsToIgnore { get => targetsToIgnore; set => targetsToIgnore = value; }

    public int SourceId() => -1;  

    public Transform Source() => transform;
    #endregion


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        mesh = GetComponent<MeshRenderer>();
        col = GetComponent<Collider>();
        damageCollider = GetComponentInChildren<BaseDamageCollider>();
    }

    public void Init()
    {
        initialPos = transform.position;
        initialRotation = transform.rotation;

        damageCollider.Init();

        rockMaterial = new PhysicsMaterial
        {
            bounciness = 0.2f,
            dynamicFriction = 0.8f,
            staticFriction = 0.9f,
            bounceCombine = PhysicsMaterialCombine.Maximum,
            frictionCombine = PhysicsMaterialCombine.Maximum
        };

        col.material = rockMaterial;

        activated = false;

    }

    private void Update()
    {
        if (!activated) return;

        bool isMoving =
            rb.linearVelocity.sqrMagnitude > stopVelocity * stopVelocity ||
            rb.angularVelocity.sqrMagnitude > stopAngularVelocity * stopAngularVelocity;

        if (isMoving)
        {
            damageCollider.EnableCollider(damageData, null, this);
        }

        if ( !isMoving)
        {
           

            if (hideCoroutine == null)
            {
                hideCoroutine = StartCoroutine(DisableRockCoroutine());
            }
        }


    }


    public void ActivateRock(float impulseForce, Vector3 fwd)
    {
        rb.mass = 100f;
        rb.linearDamping = 0.2f;
        rb.angularDamping = 2f;
        rb.useGravity = true;
        rb.isKinematic = false;
        col.enabled = true;

        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        rb.constraints = RigidbodyConstraints.None;

        rb.AddForce(fwd * impulseForce, ForceMode.Impulse);
        rb.AddTorque(transform.right * 10f, ForceMode.Impulse);

        damageData.SetFinalDamage(70, 100);

        activationCoroutine = StartCoroutine(DelayedActivation());
    }

    IEnumerator DelayedActivation()
    {
        yield return new WaitForSeconds(0.7f);
        activated = true;
    }

    public void ResetRock()
    {
        if(hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);   
            hideCoroutine = null;   
        }

        if (activationCoroutine != null)
        {
            StopCoroutine(activationCoroutine);
            activationCoroutine = null;
        }

        transform.SetPositionAndRotation(initialPos, initialRotation);

        rb.useGravity = false;
        rb.isKinematic = true;
        col.enabled = true;

        damageCollider.DisableCollider();
        mesh.enabled = true;
        activated = false;
    }

    public void HideRock()
    {
        mesh.enabled = false;
        col.enabled = false;
    }

  

    IEnumerator DisableRockCoroutine()
    {
        activated = false;

        damageCollider.DisableCollider();
        yield return new WaitForSeconds(5f);
        HideRock();  
        hideCoroutine = null;
    }

    private void OnCollisionEnter(Collision collision)
    {
        bool isMoving =
            rb.linearVelocity.sqrMagnitude > stopVelocity * stopVelocity ||
            rb.angularVelocity.sqrMagnitude > stopAngularVelocity * stopAngularVelocity;

        if (!isMoving)
            return;

        // ЗДЕСЬ ЗВУК УДАРА FMOD
        AudioEventPlayer.Play3DOneShot(ev_hit, gameObject);
    }

 
}
