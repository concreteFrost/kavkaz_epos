using UnityEngine;

public sealed class AnimalMotor : MonoBehaviour, IAIMovement, IRootMotionMovement, ILocalMovement
{
    [SerializeField, Min(0f), Tooltip("Скорость бега для животного без контроллера статов. Скорость шага берётся из NavMeshAgent при инициализации.")]
    private float runSpeedWithoutStats = 4f;
    private float walkSpeedWithoutStats;

    [Header("Поворот")]
    [SerializeField, Min(0f), Tooltip("Максимальная скорость поворота, в радианах в секунду.")]
    private float rotationSpeed = 8f;
    [SerializeField, Min(0f), Tooltip("Максимальная скорость ограниченного поворота, в радианах в секунду.")]
    private float blockedRotationSpeed = 1.5f;
    [SerializeField, Min(0.01f), Tooltip("Время сглаживания поворота, в секундах. Большее значение делает смену направления мягче.")]
    private float rotationSmoothTime = 0.15f;

    private AgentController agentController;
    private CharacterStatsController stats;
    private IDamagable damageController;
    private Transform rotateTarget;
    private float rotationVelocity;
    private Animator attackAnimator;
    private float strafeInput;

    public Transform RotateTarget => rotateTarget;
    public bool IsStrafing { get; private set; }
    public float StrafeInput => IsMovementBlocked ? 0f : strafeInput * AnimatorParameters.walkSpeed;
    public float LocalMoveSpeed => stats != null ? stats.Speed.StrafeSpeed : agentController.MoveSpeed;
    private bool IsMovementBlocked => StopMove || (damageController != null &&
        (damageController.IsDead || damageController.IsDamaged || damageController.IsKnockedOut));

    public bool StopMove { get; set; }
    public bool BlockRotation { get; set; }
    public bool IsSprinting { get; set; }
    public float Speed => agentController != null ? agentController.Speed : 0f;
    public float InputMagnitude => GetInputMagnitude();

    /// <summary>Переводит фактическую скорость в шкалу анимации покоя, ходьбы и бега.</summary>
    private float GetInputMagnitude()
    {
        if (agentController == null) return 0f;

        float walkSpeed = stats != null ? stats.Speed.WalkSpeed : walkSpeedWithoutStats;
        if (walkSpeed <= 0f) return 0f;

        float speed = Speed;
        if (speed <= walkSpeed)
            return Mathf.Clamp01(speed / walkSpeed) * AnimatorParameters.walkSpeed;

        float runSpeed = stats != null ? stats.Speed.RunSpeed : Mathf.Max(walkSpeed, runSpeedWithoutStats);
        float run = Mathf.InverseLerp(walkSpeed, runSpeed, speed);
        return Mathf.Lerp(AnimatorParameters.walkSpeed, AnimatorParameters.runningSpeed, run);
    }

    public void Init(AgentController agentController, CharacterStatsController stats = null, IDamagable damageController = null)
    {
        this.agentController = agentController;
        walkSpeedWithoutStats = agentController.MoveSpeed;
        this.stats = stats;
        this.damageController = damageController;
        rotationVelocity = 0f;
    }

    private void Update()
    {
        if (agentController == null || !agentController.IsOnNavMesh) return;

        bool stop = IsMovementBlocked;
        agentController.SetStopped(stop);
        if (stop)
        {
            strafeInput = 0f;
            rotationVelocity = 0f;
            return;
        }

        if (stats != null)
            agentController.SetSpeed(IsStrafing ? stats.Speed.StrafeSpeed : IsSprinting ? stats.Speed.RunSpeed : stats.Speed.WalkSpeed);
        else
            agentController.SetSpeed(IsSprinting ? Mathf.Max(walkSpeedWithoutStats, runSpeedWithoutStats) : walkSpeedWithoutStats);

        if (IsStrafing && rotateTarget != null)
        {
            RotateToTarget(rotateTarget.position);
            return;
        }

        Vector3 direction = agentController.Velocity;
        if (direction.sqrMagnitude > 0f)
            RotateToDirection(direction);
        else if (rotateTarget != null)
            RotateToTarget(rotateTarget.position);
    }

    public void MoveCharacter(Vector3 destination)
    {
        agentController.SendAgentToPosition(destination);
    }

    public bool TryMoveTo(Vector3 destination) => agentController.TryMoveTo(destination);

    public bool TryMoveTo(Vector3 destination, out float pathDistance) => agentController.TryMoveTo(destination, out pathDistance);

    public void StopMovement()
    {
        strafeInput = 0f;
        if (agentController != null)
            agentController.StopAgent();
    }

    public void SetStrafe(bool active)
    {
        IsStrafing = active;
        if (!active) strafeInput = 0f;
    }

    public void MoveLocal(Vector3 direction)
    {
        if (agentController == null || !agentController.IsOnNavMesh || IsMovementBlocked)
        {
            strafeInput = 0f;
            return;
        }

        direction.y = 0f;
        Vector3 right = transform.right;
        if (rotateTarget != null)
        {
            Vector3 toTarget = rotateTarget.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0f)
                right = Vector3.Cross(Vector3.up, toTarget.normalized);
        }
        Vector3 normalized = direction.normalized;
        float side = Vector3.Dot(right, normalized);
        float forward = Vector3.Dot(Vector3.Cross(right, Vector3.up), normalized);
        if (Mathf.Abs(forward) > Mathf.Abs(side) || side == 0f || LocalMoveSpeed <= 0f)
        {
            StopMovement();
            return;
        }

        // Боковой шаг идёт относительно цели и не увеличивает радиус обхода из-за сглаживания поворота.
        strafeInput = Mathf.Sign(side);
        agentController.MoveAgentToPosition(right * strafeInput * LocalMoveSpeed * Time.deltaTime);
    }

    public void SetLockTarget(Transform target)
    {
        rotateTarget = target;
    }

    public void ResetLockTarget()
    {
        rotateTarget = null;
    }

    public void ResetSprint()
    {
        IsSprinting = false;
    }

    public void RotateToTarget(Vector3 targetPosition)
    {
        RotateToDirection(targetPosition - transform.position);
    }

    public void RotateToDirection(Vector3 direction)
    {
        if (Time.deltaTime <= 0f) return;

        direction.y = 0f;
        if (direction.sqrMagnitude == 0f)
        {
            rotationVelocity = 0f;
            return;
        }

        float speed = BlockRotation ? blockedRotationSpeed : rotationSpeed;
        if (speed <= 0f)
        {
            rotationVelocity = 0f;
            return;
        }

        float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref rotationVelocity,
            rotationSmoothTime, speed * Mathf.Rad2Deg, Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    public void SetAttackMotion(Animator animator, bool active)
    {
        if (active) StopMovement();
        attackAnimator = active ? animator : null;
    }

    private void OnAnimatorMove()
    {
        if (attackAnimator != null && agentController != null)
            agentController.MoveAgentToPosition(attackAnimator.deltaPosition);
    }

    private void OnDisable()
    {
        SetStrafe(false);
        SetAttackMotion(null, false);
        StopMovement();
    }
}
