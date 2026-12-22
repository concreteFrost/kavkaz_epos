using UnityEngine;

public class LastBonfire : Bonfire
{
    public override string ActionText() => "Переместиться";
    public override string InteractionName()
    {
        return travelLevel.biomName;
    }


    [SerializeField] private BiomInfoSO travelLevel;
    [Tooltip("Точка появления на целевом уровне. Если не задана, используется точка по умолчанию.")]
    [SerializeField] private SpawnPositionSO spawnPosition;

    public override void Interact(IInteractor interactor)
    {
        if (travelLevel == null || !BonfireManager.CanFastTravel()) return;

        if (!SceneTransitionManager.CanLoadScene(travelLevel.biomName))
        {
            BonfireMessage?.Invoke("Это место пока недоступно для путешествия");
            return;
        }

        interactor.StatsController.ResetAllStats();
        interactor.StatsModifier.ClearNegativeStatEffects();

        SceneTransitionManager.Instance.TravelToLevel(travelLevel.biomName, spawnPosition);

    }

    public string GetDestinationName() => travelLevel?.biomName;

}
