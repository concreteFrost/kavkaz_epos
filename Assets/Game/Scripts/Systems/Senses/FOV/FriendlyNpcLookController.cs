using UnityEngine;

/// <summary>Находит игрока рядом с дружественным персонажем и передаёт его как цель взгляда для IK.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("AI/Friendly NPC Look Controller")]
public sealed class FriendlyNpcLookController : MonoBehaviour
{
    [Header("Обнаружение")]
    [SerializeField, Tooltip("Радиус, угол обзора, препятствия и интервал проверки, при которых персонаж замечает игрока.")]
    private FovDataSO fovData;

    [Header("Сила поворота")]
    [SerializeField, Range(0f, 1f), Tooltip("Общая сила взгляда поверх анимации.")]
    private float lookWeight = 1f;
    [SerializeField, Range(0f, 1f), Tooltip("Доля поворота головы.")]
    private float headWeight = 0.8f;
    [SerializeField, Range(0f, 1f), Tooltip("Доля поворота корпуса.")]
    private float bodyWeight = 0.05f;

    [Header("Разворот корпуса")]
    [SerializeField, Min(0.01f), Tooltip("Время в секундах, за которое голова перестаёт следить за игроком, когда корпус начинает разворот.")]
    private float suspendFadeTime = 0.1f;

    private HumanoidAIMotor motor;
    private HumanoidAnimatorIK ik;
    private bool isSuspended;
    private AIFov fov;
    private float nextCheckTime;

    public void Init(HumanoidAIMotor motor, HumanoidAnimatorIK ik, Transform eyes)
    {
        if (fovData == null)
        {
            Debug.LogError("Назначьте данные обзора дружественного персонажа.", this);
            return;
        }

        this.motor = motor;
        this.ik = ik;
        ik.SetLookWeights(lookWeight, headWeight, bodyWeight);
        // EnemyFOVController здесь не подходит: его события включают боевой расход выносливости игрока.
        fov = new AIFov(eyes, motor.transform, fovData.objectsToScan, fovData.obstacleMask, fovData.layerToIgnore, fovData.initialScanBufferSize);
        nextCheckTime = Time.time + Random.Range(0f, fovData.targetCheckInterval);
    }

    /// <summary>Отключает слежение головой, например на время разворота корпуса.</summary>
    public void Suspend()
    {
        if (fov == null || isSuspended) return;

        isSuspended = true;
        motor.ResetLockTarget();
        ik.SuspendLook(suspendFadeTime);
    }

    /// <summary>Возобновляет слежение и сразу ищет игрока, не дожидаясь очередной проверки.</summary>
    public void Resume()
    {
        if (!isSuspended) return;

        isSuspended = false;
        nextCheckTime = Time.time;
        ik.ResumeLook();
    }

    private void Update()
    {
        if (fov == null || isSuspended || Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + fovData.targetCheckInterval;

        IDamagable target = fov.PotentialTarget(fovData.viewRadius, fovData.viewAngle);
        if (target == null)
            motor.ResetLockTarget();
        else
            motor.SetLockTarget(target.GetAimTransform());
    }

    private void OnDisable()
    {
        if (motor != null) motor.ResetLockTarget();
    }
}
