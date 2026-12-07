using UnityEngine;

public class AnimalEnemyWaitForTargetState : BaseWaitForTargetState<AnimalEnemyBrainContext>
{
    [SerializeField, Min(0f)]
    private float pathCheckInterval = 0.2f;
    protected override float PathCheckInterval => pathCheckInterval;
    protected override bool AdvanceTimerBetweenChecks => true;
}
