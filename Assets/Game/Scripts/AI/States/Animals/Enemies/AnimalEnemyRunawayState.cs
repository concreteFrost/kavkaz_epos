public class AnimalEnemyRunawayState : BaseMoveToPositionState<AnimalEnemyBrainContext>
{
    protected override bool ValidatePathEachFrame => false;
    protected override bool StopOnExit => true;
}
