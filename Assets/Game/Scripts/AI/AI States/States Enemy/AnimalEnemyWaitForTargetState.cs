using UnityEngine;

public class AnimalEnemyWaitForTargetState : BaseWaitForTargetState<AnimalEnemyBrainContext>
{
    [SerializeField, Min(0.01f), Tooltip("Интервал проверки пути к недоступной цели, в секундах.")]
    private float pathCheckInterval = 0.2f;
    protected override float PathCheckInterval => pathCheckInterval;
    protected override bool AdvanceTimerBetweenChecks => true;
}
