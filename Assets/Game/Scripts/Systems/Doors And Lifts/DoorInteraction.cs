using UnityEngine;

public class DoorInteraction : MonoBehaviour, IInteractable
{
    [SerializeField] Door door;

    [SerializeField] bool isInteractableSide = true;

    public string InteractionName() => door.doorName;

    public ItemInteractionType InteractType() => ItemInteractionType.Door;
    public bool HasInteracted 
    {
        get => door.isOpened;
        set => door.isOpened = value;
    }


    public string ActionText() => !door.isOpened ? "Открыть" : "";

    public bool CanInteract() => !door.isOpened;

    public bool IsFacingDoor(Vector3 position, Vector3 forward)
    {
        // Направление к плоскости двери не меняется при входе в зону взаимодействия.
        Vector3 normal = door.transform.forward;
        normal.y = 0f;
        forward.y = 0f;
        float side = Vector3.Dot(door.transform.position - position, normal);
        return Vector3.Dot(forward, normal) * side > 0f;
    }

    public void Interact(IInteractor picker)
    {
      
        if (!CanInteract())
            return;

        if (!isInteractableSide)
        {
            door.SendDoorMessage("c этой стороны не открыть");
            door.PlayLockedEvent();
            return;
        }

        door.OpenDoor(picker);
    }

    private void OnDrawGizmos()
    {
        Color isInteractable = isInteractableSide ? Color.green : Color.red;
        GizmoDrawer.DrawWithCube(isInteractable, transform, transform.localScale);
    }
}

