using System;
using UnityEngine;

/// <summary>Направляет голову животного к цели мотора поверх анимации, без Humanoid IK.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Animation/Animal Animator Look At")]
public sealed class AnimalAnimatorLookAt : MonoBehaviour
{
    [Serializable]
    private struct LookBone
    {
        [Tooltip("Кость цепочки. Укажите кости по порядку от основания шеи до головы.")]
        public Transform bone;
        [Min(0f), Tooltip("Доля общего поворота. Значения автоматически нормализуются для всей цепочки.")]
        public float weight;
    }

    [Header("Кости")]
    [SerializeField, Tooltip("Цепочка от основания шеи до головы. Последняя кость задаёт направление взгляда.")]
    private LookBone[] bones;
    [SerializeField, Tooltip("Направление морды в локальных координатах последней кости. Зависит от скелета модели.")]
    private Vector3 headForward = Vector3.forward;

    [Header("Ограничения относительно корпуса")]
    [SerializeField, Range(0f, 180f), Tooltip("Предельный угол взгляда влево и вправо, в градусах.")]
    private float maxYaw = 70f;
    [SerializeField, Range(0f, 89f), Tooltip("Предельный угол взгляда вверх, в градусах.")]
    private float maxPitchUp = 35f;
    [SerializeField, Range(0f, 89f), Tooltip("Предельный угол взгляда вниз, в градусах.")]
    private float maxPitchDown = 35f;
    [SerializeField, Range(0f, 180f), Tooltip("Предельная суммарная поправка к направлению головы из анимации, в градусах.")]
    private float maxCorrection = 100f;

    [Header("Плавность и включение")]
    [SerializeField, Range(0f, 1f), Tooltip("Сила влияния взгляда на анимацию.")]
    private float weight = 1f;
    [SerializeField, Min(0.01f), Tooltip("Время сглаживания направления взгляда, в секундах.")]
    private float directionSmoothTime = 0.12f;
    [SerializeField, Min(0.01f), Tooltip("Время включения и выключения взгляда, в секундах.")]
    private float weightSmoothTime = 0.2f;
    [SerializeField, Tooltip("Включать взгляд только при боковом движении. Иначе использовать любую назначенную цель мотора.")]
    private bool onlyWhileStrafing = true;

    private Animator animator;
    private AnimalMotor motor;
    private IDamagable damage;
    private Quaternion[] animationRotations;
    private Quaternion[] appliedRotations;
    private float totalBoneWeight;
    private float currentWeight;
    private float weightVelocity;
    private float yaw;
    private float pitch;
    private float yawVelocity;
    private float pitchVelocity;
    private float lookDistance;
    private bool poseApplied;
    private bool initialized;

    /// <summary>Связывает взгляд с аниматором, целью мотора и состоянием животного.</summary>
    public void Init(Animator animator, AnimalMotor motor, IDamagable damage)
    {
        RestoreAnimationPose();
        initialized = false;
        this.animator = animator;
        this.motor = motor;
        this.damage = damage;
        totalBoneWeight = 0f;
        if (animator == null || motor == null || bones == null || bones.Length == 0 || headForward.sqrMagnitude == 0f) return;

        for (int i = 0; i < bones.Length; i++)
        {
            Transform bone = bones[i].bone;
            if (bone == null || !bone.IsChildOf(animator.transform) ||
                (i > 0 && (bone == bones[i - 1].bone || !bone.IsChildOf(bones[i - 1].bone))))
            {
                Debug.LogError("Назначьте цепочку костей взгляда по порядку от основания шеи до головы внутри скелета животного.", this);
                return;
            }
            totalBoneWeight += Mathf.Max(0f, bones[i].weight);
        }
        if (totalBoneWeight <= 0f) return;

        animationRotations = new Quaternion[bones.Length];
        appliedRotations = new Quaternion[bones.Length];
        ResetSmoothing();
        initialized = true;
    }

    private void Update() => RestoreAnimationPose();

    private void LateUpdate()
    {
        float deltaTime = animator != null && animator.updateMode == AnimatorUpdateMode.UnscaledTime
            ? Time.unscaledDeltaTime : Time.deltaTime;
        UpdateLook(deltaTime);
    }

    private void UpdateLook(float deltaTime)
    {
        if (!initialized) return;
        RestoreAnimationPose();
        if (!animator.isActiveAndEnabled || !motor.isActiveAndEnabled || motor.StopMove || motor.BlockRotation ||
            (damage != null && (damage.IsDead || damage.IsKnockedOut || damage.IsDamaged)))
        {
            ResetSmoothing();
            return;
        }

        Transform head = bones[bones.Length - 1].bone;
        Transform target = motor.RotateTarget;
        bool canLook = target != null && (!onlyWhileStrafing || motor.IsStrafing);
        if (deltaTime <= 0f) return;

        if (canLook)
        {
            Vector3 direction = motor.transform.InverseTransformDirection(target.position - head.position);
            if (direction.sqrMagnitude > 0f)
            {
                lookDistance = direction.magnitude;
                float targetYaw = Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);
                float targetPitch = Mathf.Clamp(Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg,
                    -maxPitchDown, maxPitchUp);
                yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, directionSmoothTime, Mathf.Infinity, deltaTime);
                pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity, directionSmoothTime, Mathf.Infinity, deltaTime);
            }
            else canLook = false;
        }

        currentWeight = Mathf.SmoothDamp(currentWeight, canLook ? weight : 0f, ref weightVelocity,
            weightSmoothTime, Mathf.Infinity, deltaTime);
        if (currentWeight <= 0f) return;

        Vector3 desiredDirection = motor.transform.rotation * Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
        ApplyLookDirection(head, desiredDirection);
    }

    private void ApplyLookDirection(Transform head, Vector3 desiredDirection)
    {
        Vector3 animatedForward = head.TransformDirection(headForward).normalized;
        Quaternion correction = Quaternion.FromToRotation(animatedForward, desiredDirection);
        correction = Quaternion.RotateTowards(Quaternion.identity, correction, maxCorrection);
        Vector3 aimPosition = head.position + Quaternion.Slerp(Quaternion.identity, correction, currentWeight) * animatedForward * lookDistance;
        float remainingWeight = totalBoneWeight;
        for (int i = 0; i < bones.Length; i++)
        {
            Transform bone = bones[i].bone;
            animationRotations[i] = bone.localRotation;
            float boneWeight = Mathf.Max(0f, bones[i].weight);
            float influence = remainingWeight > 0f ? Mathf.Clamp01(boneWeight / remainingWeight) : 0f;
            remainingWeight -= boneWeight;
            // Поворот шеи сдвигает голову: пересчитываем направление, чтобы последняя кость смотрела точно в цель.
            Quaternion limitedCorrection = Quaternion.FromToRotation(animatedForward, aimPosition - head.position);
            limitedCorrection = Quaternion.RotateTowards(Quaternion.identity, limitedCorrection, maxCorrection * currentWeight);
            correction = Quaternion.FromToRotation(head.TransformDirection(headForward), limitedCorrection * animatedForward);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, correction, influence) * bone.rotation;
            appliedRotations[i] = bone.localRotation;
        }
        poseApplied = true;
    }

    /// <summary>Убирает предыдущую поправку, если анимация или физика ещё не обновили кость.</summary>
    private void RestoreAnimationPose()
    {
        if (!poseApplied) return;
        for (int i = 0; i < bones.Length; i++)
        {
            Transform bone = bones[i].bone;
            // Сравнение не позволяет затереть новую позу Animator или физики при другом порядке обновления.
            if (bone != null && bone.localRotation == appliedRotations[i])
                bone.localRotation = animationRotations[i];
        }
        poseApplied = false;
    }

    private void ResetSmoothing()
    {
        currentWeight = 0f;
        weightVelocity = 0f;
        yaw = pitch = yawVelocity = pitchVelocity = 0f;
    }

    private void OnDisable()
    {
        RestoreAnimationPose();
        ResetSmoothing();
    }
}
