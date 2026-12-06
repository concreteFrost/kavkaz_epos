public class AnimalFriendlyServiceLocator : AnimalServiceLocator<AnimalFriendlyBrainContext>
{
    protected override AnimalFriendlyBrainContext Context()
    {
        return new AnimalFriendlyBrainContext(motor, transform.position, animatorController, audioController, agentController);
    }

    // private void Start()
    // {
    //     base.Init();
    // }
}
