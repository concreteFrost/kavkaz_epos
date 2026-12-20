using UnityEngine;
using System;

/// <summary>Следует за назначенной целью и ждёт, если полный разрешённый путь отсутствует.</summary>
public sealed class FriendlyAnimalFollowState : AIState<AnimalFriendlyBrainContext>
{
    [SerializeField, Min(0.1f), Tooltip("Дистанция остановки возле игрока, в метрах.")]
    private float stopDistance = 2f;
    [SerializeField, Min(0.1f), Tooltip("Дистанция возобновления движения; должна превышать дистанцию остановки.")]
    private float resumeDistance = 3f;
    [SerializeField, Min(0.01f), Tooltip("Радиус поиска позиции игрока на разрешённой навигационной сетке.")]
    private float targetSampleDistance = 0.75f;
    [SerializeField, Min(0.1f), Tooltip("При таком расстоянии до игрока животное переходит на бег; ближе — на шаг.")]
    private float runDistance = 6f;
    [SerializeField, Min(0.1f), Tooltip("Расстояние до финальной точки, при котором животное переходит в покой.")]
    private float finalArrivalDistance = 1f;

    private Transform target;
    private bool moving;
    private float finalStoppingDistance;
    public bool IsMovingToFinalDestination { get; private set; }
    public event Action FinalDestinationReached;

    public void SetTarget(Transform value)
    {
        target = value;
        IsMovingToFinalDestination = false;
    }

    /// <summary>Меняет цель на финальную точку и сразу сбрасывает бег и прежний маршрут.</summary>
    public void SetFinalDestination(Transform value, float stoppingDistance)
    {
        Stop();
        target = value;
        IsMovingToFinalDestination = true;
        finalStoppingDistance = Mathf.Max(finalArrivalDistance, stoppingDistance);
    }

    public override void Enter()
    {
        context.motor.ResetLockTarget();
        context.motor.ResetSprint();
        context.motor.StopMovement();
        moving = false;
    }

    public override AIStateResult Run()
    {
        if (target == null)
        {
            Stop();
            if (IsMovingToFinalDestination) FinishFinalApproach();
            return AIStateResult.None;
        }

        float distanceSquared = (target.position - context.self.position).sqrMagnitude;
        float threshold = moving ? stopDistance : Mathf.Max(resumeDistance, stopDistance);
        if ((!IsMovingToFinalDestination && distanceSquared <= threshold * threshold) || context.animatorController.IsSpecialActionInProgress)
        {
            Stop();
            return AIStateResult.None;
        }

        var navigation = context.agentController;
        if (!navigation.TryProjectToNavMesh(target.position, targetSampleDistance, out var destination))
        {
            Stop();
            return AIStateResult.None;
        }

        if (IsMovingToFinalDestination)
        {
            if (!context.motor.TryMoveTo(destination, out float pathDistance))
            {
                Stop();
                return AIStateResult.None;
            }
            if (pathDistance <= finalStoppingDistance)
            {
                Stop();
                FinishFinalApproach();
                return AIStateResult.None;
            }
        }
        else if (!navigation.TryMoveTo(destination))
        {
            Stop();
            return AIStateResult.None;
        }

        moving = true;
        context.motor.IsSprinting = !IsMovingToFinalDestination && distanceSquared >= runDistance * runDistance;
        return AIStateResult.None;
    }

    public override void Exit() => Stop();

    private void FinishFinalApproach()
    {
        target = null;
        IsMovingToFinalDestination = false;
        FinalDestinationReached?.Invoke();
    }

    private void Stop()
    {
        if (context == null) return;
        context.motor.StopMovement();
        context.motor.ResetSprint();
        moving = false;
    }
}
