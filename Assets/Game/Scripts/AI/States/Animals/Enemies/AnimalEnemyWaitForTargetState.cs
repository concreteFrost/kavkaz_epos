using UnityEngine;

public class AnimalEnemyWaitForTargetState : BaseWaitForTargetState<AnimalEnemyBrainContext>
{
    protected override bool ResetSprintOnEnter => true;
}
