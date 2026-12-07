public class AnimalFriendlyServiceLocator : AnimalServiceLocator<AnimalFriendlyBrainContext>
{
    protected override AnimalFriendlyBrainContext Context()
    {
        return new AnimalFriendlyBrainContext(motor, transform.position, animatorController, audioController, agentController);
    }

    private void Start()
    {
        if (FindAnyObjectByType<CharactersManager>() == null)
        {
            UnityEngine.Debug.Log("Менеджер персонажей не найден. Инициализация животного в тестовой сцене.", this);
            Init();
        }
    }
}
