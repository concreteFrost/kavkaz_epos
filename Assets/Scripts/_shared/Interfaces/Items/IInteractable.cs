using UnityEngine;


public enum ItemInteractionType
{
    Item = 0,
    Chest = 1,
    Door = 2,
    NPC = 3,
    None = 4,
}

public interface IInteractable
{
    // ��� �������� , ��� � ��
    string InteractionName();

    // ������������ ����� �������������� (���������, �������� � ��)
    string ActionText();

    // ���������� �������� ��������������
    ItemInteractionType InteractType();

    public bool HasInteracted { get; set; }
    bool CanInteract();

    void Interact(IInteractor picker);

}

