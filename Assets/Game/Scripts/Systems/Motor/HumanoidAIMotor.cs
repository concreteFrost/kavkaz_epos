
using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class HumanoidAIMotor : BaseHumanoidMotor, ICombatMovement
{

    AgentController agentController;
    public Coroutine strafeCoroutine;
    Coroutine IStrafeMovement.strafeCoroutine => strafeCoroutine;
    public bool CanMoveBackward => true;

    /// <summary>Прыжок длится с момента входа на линк, чтобы ИИ не сбросил путь до отрыва от земли.</summary>
    public override bool IsJumping => isJumping || agentController.IsOnLink;

    public LayerMask wallLayer = 1 << 8;

    [Header("Препятствия при боковом движении")]
    [Tooltip("Слои препятствий для strafe. По умолчанию Default; при необходимости добавьте слои геометрии окружения.")]
    public LayerMask strafeObstacleMask = 1 << 0;

    [Min(0f)]
    [Tooltip("Интервал проверки направления в секундах. Ноль включает проверку каждый кадр.")]
    public float strafeObstacleCheckInterval = 0.2f;

    [Min(0f)]
    [Tooltip("Минимальная длина луча от центра тела. На высокой скорости она увеличивается с учётом интервала проверки и радиуса агента.")]
    public float strafeObstacleCheckDistance = 0.8f;

    private Collider bodyCollider;


    public void Init(BaseHumanoidAnimatorController anim, AgentController agentController)
    {
        this.animator = anim;
        this.agentController = agentController;
        bodyCollider = GetComponent<Collider>();

        // Animator
        //animator.Animator().updateMode = AnimatorUpdateMode.Normal;
        animator.Animator().applyRootMotion = false;
        animationSmooth = 0.2f;

        // NavMeshAgent

        isGrounded = true;

    }


    public override void UpdateAnimatorLocomotion()
    {
        base.UpdateAnimatorLocomotion();
    }

    #region Target Lock Control
    public void SetLockTarget(Transform target)
    {
        rotateTarget = target;
    }

    public void ResetLockTarget()
    {
        rotateTarget = null;
    }
    #endregion


    #region Rotation Control

    public override void RotateToTarget(Vector3 targetPosition)
    {
        //if (moveDirection.sqrMagnitude < 0.1f) return;
        base.RotateToTarget(targetPosition);

        //Debug.Log("rotating to target");
    }

    public override void RotateToDirection(Vector3 direction)
    {
        base.RotateToDirection(direction);
    }


    #endregion

    #region Agent Control
    public override void StopMovement()
    {

        agentController.StopAgent();
        moveDirection = Vector3.zero;
        inputMagnitude = 0f;


    }

    public void ResetSprint()
    {
        isSprinting = false;
    }

    #endregion

    #region Motor Control
    public override void UpdateMotor(float jumpHeight)
    {

        CheckGround();
        AirControl();
        ControlJumpBehaviour(jumpHeight);

    }

    public override void MoveCharacter(Vector3 direction)
    {
        UpdateMoveDirection(direction);
        agentController.SendAgentToPosition(direction);
    }

    public bool TryMoveTo(Vector3 destination)
    {
        if (!agentController.TryMoveTo(destination)) return false;

        UpdateMoveDirection(destination);
        return true;
    }

    public bool TryMoveTo(Vector3 destination, out float pathDistance)
    {
        if (!agentController.TryMoveTo(destination, out pathDistance)) return false;

        UpdateMoveDirection(destination);
        return true;
    }

    private void UpdateMoveDirection(Vector3 destination)
    {
        Vector3 desiredDir = (destination - transform.position).normalized;
        desiredDir.y = 0f;
        moveDirection = desiredDir;
    }

    public void MoveLocal(Vector3 direction)
    {

        Vector3 velocity =
            direction.normalized * agentController.agent.speed * Time.deltaTime;

        agentController.MoveAgentToPosition(velocity);

        moveDirection = direction.normalized; // для анимации
    }




    public override void Dodge(Vector2 dir)
    {
        isDodging = true;

        float _dodgeX = 0f;
        float _dodgeY = 0f;

        if (dir.sqrMagnitude < 0.01f)
        {
            _dodgeY = -1f;
        }
        else if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            _dodgeX = Mathf.Sign(dir.x);
        }
        else
        {
            _dodgeY = Mathf.Sign(dir.y);
        }

        dodgeX = _dodgeX;
        dodgeY = _dodgeY;
    }

    public override void SetStrafe(bool isStrafing)
    {
        base.isStrafing = isStrafing;
    }
    #endregion

    #region Strafe Control

    public void StartStrafe(Transform self, Transform target)
    {
        if (strafeCoroutine != null || self == null || target == null)
            return;

        strafeCoroutine = StartCoroutine(StrafeCoroutine(self, target));
    }

    private IEnumerator StrafeCoroutine(Transform self, Transform target)
    {
        int movementChoice = Random.Range(0, 3);
        bool isBlocked = false;
        float nextObstacleCheck = Time.time;
        float elapsed = 0f;
        const float maxStrafeTime = 3f;

        while (elapsed < maxStrafeTime && target != null)
        {
            Vector3 toTarget = target.position - self.position;
            toTarget.y = 0f;
            Vector3 direction = GetStrafeDirection(toTarget.normalized, movementChoice);

            if (Time.time >= nextObstacleCheck)
            {
                nextObstacleCheck = Time.time + strafeObstacleCheckInterval;
                isBlocked = IsStrafeDirectionBlocked(direction);

                // При препятствии проверяем оставшиеся направления без нового случайного выбора.
                for (int attempt = 1; isBlocked && attempt < 3; attempt++)
                {
                    int alternative = (movementChoice + attempt) % 3;
                    Vector3 candidate = GetStrafeDirection(toTarget.normalized, alternative);
                    if (IsStrafeDirectionBlocked(candidate)) continue;
                    movementChoice = alternative;
                    direction = candidate;
                    isBlocked = false;
                }
            }

            if (isBlocked)
            {
                if (moveDirection.sqrMagnitude > 0f)
                    StopMovement();
            }
            else
            {
                MoveLocal(direction);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        StopMovement();
        strafeCoroutine = null;
    }

    private static Vector3 GetStrafeDirection(Vector3 toTarget, int choice) => choice switch
    {
        0 => Vector3.Cross(Vector3.up, toTarget),
        1 => -Vector3.Cross(Vector3.up, toTarget),
        _ => -toTarget
    };

    /// <summary>Проверяет направление одним лучом без выделения массива результатов и без учёта триггеров.</summary>
    private bool IsStrafeDirectionBlocked(Vector3 direction)
    {
        if (direction.sqrMagnitude == 0f)
            return true;

        var agent = agentController.agent;
        float distance = Mathf.Max(strafeObstacleCheckDistance,
            agent.radius + agent.speed * strafeObstacleCheckInterval);

        return Physics.Raycast(bodyCollider.bounds.center, direction, distance,
            strafeObstacleMask, QueryTriggerInteraction.Ignore);
    }

    public void StopStrafe()
    {
        if (strafeCoroutine == null)
            return;

        StopCoroutine(strafeCoroutine);
        strafeCoroutine = null;
        StopMovement();
    }
    #endregion

    /// <summary>Сбрасывает движение и блокировки прерванного действия перед отключением анимации.</summary>
    public void ResetCombatMovement()
    {
        StopStrafe();
        StopMovement();
        ResetLockTarget();
        SetStrafe(false);
        IsDodging = false;
        StopMove = false;
        BlockRotation = false;
        animator.Animator().applyRootMotion = false;
    }

    #region Root Motion Control
    public override void UseRootMotion()
    {

    }

    public override void UseRootMotionWithObstacles()
    {

    }



    #endregion

    #region Ground Control
    protected override void CheckGround()
    {
        if (isJumping)
        {
            isGrounded = false;
            return;
        }

        isGrounded = true;
        groundDistance = 0f;
        verticalVelocity = 0f;
    }

    protected override void CheckGroundDistance()
    {
        // Для ИИ на NavMeshAgent дистанцию до земли можно считать 0
        groundDistance = 0f;
    }

    #endregion

    #region Jump Control

    public override void Jump(float jumpTimer)
    {
        //base.Jump(jumpTimer);
    }

    IEnumerator TraverseOffMeshLink(OffMeshLinkData data, float height)
    {
        agentController.StartJump();
        isJumping = true;
        isGrounded = false;

        Vector3 start = transform.position;
        Vector3 end = data.endPos + Vector3.up * agentController.agent.baseOffset; // фиксируем ДО прыжка

        yield return JumpParabola(start, end, 1.2f);

        agentController.FinishJump();

        // Ждём один кадр — агент обновит isOnOffMeshLink → false
        yield return null;

        isGrounded = true;
        isJumping = false;
    }
    IEnumerator JumpParabola(Vector3 start, Vector3 end, float height)
    {
        float t = 0f;

        float distance = Vector3.Distance(start, end);
        float horizontalSpeed = 1f; // м/с — подбирается визуально

        float duration = distance / horizontalSpeed;
        duration = Mathf.Clamp(duration, 0.35f, 1.2f);

        //animator.CrossFadeInFixedTime("Jump", 0.1f);

        while (t < 1f)
        {
            t = Mathf.Min(t + Time.deltaTime / duration, 1f);

            float yOffset = 4f * height * t * (1 - t);
            Vector3 pos = Vector3.Lerp(start, end, t);
            pos.y += yOffset;

            transform.position = pos;
            agentController.HoldLandingPosition(end);
            RotateToDirection(end - start);

            yield return null;
        }

        transform.position = end;
    }


    protected override void ControlJumpBehaviour(float jumpHeight)
    {
        if (agentController.agent.isOnOffMeshLink && !isJumping)
        {
            isJumping = true; // сразу блокируем повторный запуск
            StartCoroutine(TraverseOffMeshLink(
                agentController.agent.currentOffMeshLinkData, jumpHeight));
            base.Jump(jumpHeight);
        }
    }

    public override void AirControl()
    {
        if (isGrounded) return;

        // Для AI можно просто обновлять moveDirection для анимации
        moveDirection.y = 0;
        moveDirection.x = Mathf.Clamp(moveDirection.x, -1f, 1f);
        moveDirection.z = Mathf.Clamp(moveDirection.z, -1f, 1f);

        // Можно хранить высоту для анимации прыжка
        if (transform.position.y > heightReached) heightReached = transform.position.y;

        // Движение NavMeshAgent в воздухе не контролируем через Rigidbody
    }
    #endregion



}
