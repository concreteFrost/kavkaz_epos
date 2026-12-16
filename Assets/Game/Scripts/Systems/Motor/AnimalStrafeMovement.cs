using System.Collections;
using UnityEngine;

public class AnimalStrafeMovement : MonoBehaviour, IStrafeMovement
{
    [Header("Боковое движение")]
    [SerializeField, Min(0f), Tooltip("Продолжительность одного отрезка обхода цели, в секундах.")]
    private float strafeDuration = 3f;
    [SerializeField, Tooltip("Слои препятствий, останавливающих боковой шаг.")]
    private LayerMask obstacleMask = 1 << 0;
    [SerializeField, Min(0f), Tooltip("Интервал проверки препятствий и края NavMesh, в секундах.")]
    private float obstacleCheckInterval = 0.2f;
    [SerializeField, Min(0f), Tooltip("Минимальное расстояние проверки перед боковым шагом.")]
    private float obstacleCheckDistance = 0.8f;

    private IAIMovement motor;
    private ILocalMovement localMovement;
    private IAINavigation navigation;
    private IDamagable damage;
    private Collider bodyCollider;
    private bool isStrafing;
    public Coroutine strafeCoroutine { get; private set; }
    public bool CanMoveBackward => false;

    public void Init(IAIMovement motor, ILocalMovement localMovement, IAINavigation navigation, IDamagable damage)
    {
        this.motor = motor;
        this.localMovement = localMovement;
        this.navigation = navigation;
        this.damage = damage;
        bodyCollider = damage.DamageCollider();
    }

    public void SetStrafe(bool active)
    {
        if (isStrafing == active) return;
        isStrafing = active;
        if (!active) StopStrafe();
        localMovement.SetStrafe(active);
    }

    public void StartStrafe(Transform self, Transform target)
    {
        if (strafeCoroutine != null || self == null || target == null || strafeDuration <= 0f || !CanMove()) return;
        Vector3 toTarget = target.position - self.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude == 0f) return;
        SetStrafe(true);
        strafeCoroutine = StartCoroutine(StrafeCoroutine(self, target));
    }

    private IEnumerator StrafeCoroutine(Transform self, Transform target)
    {
        int movementChoice = Random.Range(0, 3);
        bool blocked = false;
        float nextCheck = Time.time;
        float elapsed = 0f;
        bool wasMoving = true;
        while (elapsed < strafeDuration && target != null && CanMove())
        {
            Vector3 toTarget = target.position - self.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude == 0f) break;
            Vector3 direction = GetStrafeDirection(toTarget.normalized, movementChoice);
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + obstacleCheckInterval;
                blocked = IsBlocked(direction);
                for (int attempt = 1; blocked && attempt < 3; attempt++)
                {
                    int alternative = (movementChoice + attempt) % 3;
                    Vector3 candidate = GetStrafeDirection(toTarget.normalized, alternative);
                    if (IsBlocked(candidate)) continue;
                    movementChoice = alternative;
                    direction = candidate;
                    blocked = false;
                }
            }
            if (blocked)
            {
                if (wasMoving) motor.StopMovement();
                wasMoving = false;
            }
            else
            {
                localMovement.MoveLocal(direction);
                wasMoving = true;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        motor.StopMovement();
        strafeCoroutine = null;
    }

    private static Vector3 GetStrafeDirection(Vector3 toTarget, int choice) => choice switch
    {
        0 => Vector3.Cross(Vector3.up, toTarget),
        1 => -Vector3.Cross(Vector3.up, toTarget),
        _ => -toTarget
    };

    public void MoveLocal(Vector3 direction)
    {
        if (!CanMove() || IsBlocked(direction))
        {
            motor?.StopMovement();
            return;
        }
        localMovement.MoveLocal(direction);
    }

    private bool CanMove() => isActiveAndEnabled && motor != null && navigation.IsOnNavMesh && !motor.StopMove &&
        !damage.IsDead && !damage.IsDamaged && !damage.IsKnockedOut;

    private bool IsBlocked(Vector3 direction)
    {
        float radius = bodyCollider != null ? Mathf.Max(bodyCollider.bounds.extents.x, bodyCollider.bounds.extents.z) : 0f;
        float distance = Mathf.Max(obstacleCheckDistance, radius + localMovement.LocalMoveSpeed * obstacleCheckInterval);
        Vector3 origin = bodyCollider != null ? bodyCollider.bounds.center : transform.position;
        return !navigation.CanMoveDirectly(transform.position + direction.normalized * distance) ||
            Physics.Raycast(origin, direction, distance, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    public void StopStrafe()
    {
        if (strafeCoroutine != null) StopCoroutine(strafeCoroutine);
        strafeCoroutine = null;
        motor?.StopMovement();
    }

    private void Update()
    {
        if (strafeCoroutine != null && !CanMove()) StopStrafe();
    }

    private void OnDisable()
    {
        StopStrafe();
        isStrafing = false;
        localMovement?.SetStrafe(false);
    }
}
