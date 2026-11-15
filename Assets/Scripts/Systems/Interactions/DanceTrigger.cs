using UnityEngine;

public class DanceTrigger : MonoBehaviour, IInteractable
{
    private bool hasInteracted;
    public bool HasInteracted { get => hasInteracted; set => hasInteracted = false; }

    public string ActionText()
    {
        return "Действовать";
    }

    public bool CanInteract() => true;

    public void Interact(IInteractor picker)
    {

        if (picker is not IPlayerInteractor)
        {
            Debug.Log("picker is not player");
            return;
        }
        var playerInteraction = picker as IPlayerInteractor;

        var motor = playerInteraction.Motor;

        motor.IsDancing = !motor.IsDancing;
    }

    public string InteractionName()
    {
        return "Зов крови";
    }

    public ItemInteractionType InteractType() => ItemInteractionType.None;

}