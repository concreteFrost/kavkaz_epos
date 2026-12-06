using UnityEngine;

public sealed class AnimalMotor : MonoBehaviour, IAIMovement, IRootMotionMovement
{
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

    public bool StopMove { get; set; }
    public bool BlockRotation { get; set; }
    public bool IsSprinting { get; set; }
    public float Speed => agentController != null ? agentController.Speed : 0f;
    public float InputMagnitude => GetInputMagnitude();

    /// <summary>Переводит фактическую скорость в шкалу анимации покоя, ходьбы и бега.</summary>
    private float GetInputMagnitude()
    {
        if (agentController == null) return 0f;

        float walkSpeed = stats != null ? stats.Speed.WalkSpeed : agentController.MoveSpeed;
        if (walkSpeed <= 0f) return 0f;

        float speed = Speed;
        if (stats == null || speed <= walkSpeed)
            return Mathf.Clamp01(speed / walkSpeed) * AnimatorParameters.walkSpeed;

        float run = Mathf.InverseLerp(walkSpeed, stats.Speed.RunSpeed, speed);
        return Mathf.Lerp(AnimatorParameters.walkSpeed, AnimatorParameters.runningSpeed, run);
    }

    public void Init(AgentController agentController, CharacterStatsController stats = null, IDamagable damageController = null)
    {
        this.agentController = agentController;
        this.stats = stats;
        this.damageController = damageController;
        rotationVelocity = 0f;
    }

    private void Update()
    {
        if (agentController == null || !agentController.IsOnNavMesh) return;

        bool stop = StopMove || (damageController != null &&
            (damageController.IsDead || damageController.IsDamaged || damageController.IsKnockedOut));
        agentController.SetStopped(stop);
        if (stop)
        {
            rotationVelocity = 0f;
            return;
        }

        if (stats != null)
            agentController.SetSpeed(IsSprinting ? stats.Speed.RunSpeed : stats.Speed.WalkSpeed);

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
        rotationVelocity = 0f;
        if (agentController != null)
            agentController.StopAgent();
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
        SetAttackMotion(null, false);
        StopMovement();
    }
}
