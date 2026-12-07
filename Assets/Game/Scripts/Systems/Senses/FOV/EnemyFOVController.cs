
using System;
using System.Collections;
using UnityEngine;

public class EnemyFOVController : MonoBehaviour, ITargetLocker, IEnemyPerception
{
    [SerializeField] FovDataSO fovDataSO;
    Transform eyes;
    Transform viewDirection;

    AIFov fov;
    private float nextTargetCheckTime;
   
    public IDamagable currentTarget;
    IDamagable IEnemyPerception.currentTarget => currentTarget;

    public float checkCooldown = 0f;
    private float maxCheckCooldown = 2f;


    #region ITargetLocker Contract
    public IDamagable CurrentTarget() => currentTarget != null ? currentTarget : null;
    
    public static Action<CharacterType,string> TargetFound;
    public static Action<CharacterType,string> TargetLost;
    string fovId;
    #endregion
    private void Update()
    {
        if (currentTarget == null) return;

        if (currentTarget.IsDead || !currentTarget.DamageCollider().enabled)
        {
            ResetLockedTarget();
        }
    }

    public void Init(BaseCharacterBoneSocket boneSockets, string fovId, Transform viewDirection)
    {
        Init(boneSockets.GetEyesSocket, fovId, viewDirection);
    }

    public void Init(Transform eyes, string fovId, Transform viewDirection)
    {
        this.fovId = fovId;
        this.eyes = eyes;
        this.viewDirection = viewDirection;
        fov = new AIFov(eyes, viewDirection, fovDataSO.objectsToScan, fovDataSO.obstacleMask, fovDataSO.layerToIgnore, fovDataSO.initialScanBufferSize);
        checkCooldown = 0;
        nextTargetCheckTime = Time.time + UnityEngine.Random.Range(0f, Mathf.Max(0f, fovDataSO.targetCheckInterval));
      
    }

    public void CheckTargets()
    {
        if (fov == null || checkCooldown > 0 || Time.time < nextTargetCheckTime) return;

        nextTargetCheckTime = Time.time + Mathf.Max(0f, fovDataSO.targetCheckInterval);

        var potentialTarget = fov.PotentialTarget(fovDataSO.viewRadius, fovDataSO.viewAngle);

        if (potentialTarget == null)
        {
            ResetLockedTarget();
            return;
        }

        SetLockedTarget(potentialTarget);
    }

    public bool IsTargetVisible()
    {
        if(currentTarget == null) return false;
        return fov.IsTargetVisible(currentTarget.GetAimTransform(), fovDataSO.viewRadius, fovDataSO.viewAngle);
    }

    #region Current Target State Control
    public void SetLockedTarget(IDamagable target)
    {
        TargetFound?.Invoke(target.CharacterType, fovId);
        currentTarget = target;
    }

    public IDamagable TryGetDamagable(Transform src) => src.GetComponentInChildren<IDamagable>();   

    public void ResetLockedTarget()
    {
        if(currentTarget != null)
        {
            TargetLost?.Invoke(currentTarget.CharacterType, fovId);
            currentTarget = null;
        }
    }


    public void StartCheckCooldown()
    {
        StartCoroutine(CheckCooldownCoroutine());
    }
    #endregion

    IEnumerator CheckCooldownCoroutine()
    {
        float elapsed = 0f;

        while(elapsed < maxCheckCooldown)
        {
           
            elapsed += Time.deltaTime;
            checkCooldown = elapsed;

            yield return null;
        }

        checkCooldown = 0;
    }

    private void OnDrawGizmosSelected()
    {
        if (eyes == null || viewDirection == null || fovDataSO == null) return;

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(eyes.position, fovDataSO.viewRadius);

        Vector3 forward = viewDirection.forward;
        float halfAngle = fovDataSO.viewAngle / 2;
        Quaternion leftRotation = Quaternion.AngleAxis(-halfAngle, viewDirection.up);
        Quaternion rightRotation = Quaternion.AngleAxis(halfAngle, viewDirection.up);

        Vector3 leftBoundary = leftRotation * forward * fovDataSO.viewRadius;
        Vector3 rightBoundary = rightRotation * forward * fovDataSO.viewRadius;

        Gizmos.DrawRay(eyes.position, leftBoundary);
        Gizmos.DrawRay(eyes.position, rightBoundary);
        Gizmos.DrawRay(eyes.position, forward * fovDataSO.viewRadius);

        if (currentTarget != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(eyes.position, currentTarget.GetAimTransform().position);
        }
    }

}
