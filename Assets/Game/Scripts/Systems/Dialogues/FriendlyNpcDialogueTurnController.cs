using System;
using System.Collections;
using UnityEngine;

/// <summary>Разворачивает дружественного персонажа к собеседнику перед диалогом и возвращает обратно после него.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("AI/Friendly NPC Dialogue Turn Controller")]
public sealed class FriendlyNpcDialogueTurnController : MonoBehaviour
{
    private const float AngleEpsilon = 0.1f;

    [Header("Углы")]
    [SerializeField, Range(0f, 180f), Tooltip("Если собеседник в пределах этого угла, корпус не поворачивается: достаточно поворота головы.")]
    private float headOnlyAngle = 30f;
    [SerializeField, Range(0f, 180f), Tooltip("Начиная с этого угла используется анимация разворота на 180°, при меньшем — на 90°.")]
    private float halfTurnAngle = 135f;

    [Header("Время")]
    [SerializeField, Min(0.01f), Tooltip("Длительность разворота на 90° в секундах. Должна совпадать с длительностью состояния в аниматоре.")]
    private float quarterTurnDuration = 0.9f;
    [SerializeField, Min(0.01f), Tooltip("Длительность разворота на 180° в секундах. Должна совпадать с длительностью состояния в аниматоре.")]
    private float halfTurnDuration = 1.5f;
    [SerializeField, Min(0f), Tooltip("Пауза в секундах после диалога перед возвратом в исходное положение.")]
    private float returnDelay = 0.7f;

    private Transform self;
    private BaseHumanoidAnimatorController animatorController;
    private IDamagable damageController;
    private FriendlyNpcLookController lookController;
    private Coroutine turnRoutine;
    private Quaternion initialRotation;
    private bool hasInitialRotation;

    private bool IsIncapacitated =>
        damageController.IsDead || damageController.IsKnockedOut || damageController.IsDamaged;

    public void Init(Transform self, BaseHumanoidAnimatorController animatorController, IDamagable damageController, FriendlyNpcLookController lookController)
    {
        this.self = self;
        this.animatorController = animatorController;
        this.damageController = damageController;
        this.lookController = lookController;
    }

    /// <summary>Поворачивает персонажа к точке и вызывает onCompleted, когда можно начинать разговор.</summary>
    public void TurnTo(Vector3 position, Action onCompleted)
    {
        StopTurn();

        Vector3 direction = position - self.position;
        direction.y = 0f;
        float angle = Vector3.SignedAngle(self.forward, direction, Vector3.up);

        // Сидящий или лежащий персонаж следит за собеседником только головой.
        if (!animatorController.IsStanding || Mathf.Abs(angle) <= headOnlyAngle)
        {
            onCompleted();
            return;
        }

        // При повторном разговоре во время возврата исходным остаётся первоначальное направление.
        if (!hasInitialRotation)
        {
            initialRotation = self.rotation;
            hasInitialRotation = true;
        }

        turnRoutine = StartCoroutine(TurnToRoutine(angle, onCompleted));
    }

    /// <summary>Возвращает персонажа в положение до диалога, если он поворачивался.</summary>
    public void ReturnToInitialRotation()
    {
        StopTurn();
        if (!hasInitialRotation || !isActiveAndEnabled) return;

        turnRoutine = StartCoroutine(ReturnRoutine());
    }

    private void OnDisable()
    {
        StopTurn();

        // Корутина возврата не переживает отключение, поэтому сразу восстанавливаем направление.
        if (!hasInitialRotation) return;
        if (!IsIncapacitated) self.rotation = initialRotation;
        hasInitialRotation = false;
    }

    private void StopTurn()
    {
        if (turnRoutine == null) return;

        StopCoroutine(turnRoutine);
        turnRoutine = null;
        lookController.Resume();
    }

    private IEnumerator TurnToRoutine(float angle, Action onCompleted)
    {
        yield return Rotate(angle);
        lookController.Resume();
        turnRoutine = null;
        onCompleted();
    }

    private IEnumerator ReturnRoutine()
    {
        yield return new WaitForSeconds(returnDelay);

        float angle = Vector3.SignedAngle(self.forward, initialRotation * Vector3.forward, Vector3.up);
        if (Mathf.Abs(angle) > AngleEpsilon)
            yield return Rotate(angle);

        lookController.Resume();
        hasInitialRotation = false;
        turnRoutine = null;
    }

    private IEnumerator Rotate(float angle)
    {
        if (IsIncapacitated) yield break;

        // Иначе голова тянется к прежней точке взгляда, пока корпус вращается.
        lookController.Suspend();

        bool isHalfTurn = Mathf.Abs(angle) >= halfTurnAngle;
        float duration = isHalfTurn ? halfTurnDuration : quarterTurnDuration;
        Quaternion startRotation = self.rotation;

        // Небольшой остаток после прерванного разворота докручиваем без шагов.
        if (Mathf.Abs(angle) > headOnlyAngle)
            animatorController.PlayTurn(isRight: angle > 0f, isHalfTurn: isHalfTurn);

        for (float elapsed = Time.deltaTime; elapsed < duration; elapsed += Time.deltaTime)
        {
            if (IsIncapacitated) yield break;

            // Клип на 180° вращается равномерно, а на 90° — с разгоном и торможением: повторяем это, чтобы ноги меньше скользили.
            float progress = elapsed / duration;
            ApplyRotation(startRotation, angle * (isHalfTurn ? progress : Mathf.SmoothStep(0f, 1f, progress)));
            yield return null;
        }

        ApplyRotation(startRotation, angle);
    }

    // Вращаем на угол со знаком, а не через Slerp: у разворота на 180° сторона должна совпадать с анимацией.
    private void ApplyRotation(Quaternion startRotation, float angle) =>
        self.rotation = Quaternion.AngleAxis(angle, Vector3.up) * startRotation;
}
