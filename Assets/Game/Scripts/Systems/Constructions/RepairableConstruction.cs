
using UnityEngine;
using System.Collections.Generic;

/*
[System.Serializable]
public class BuildingState
{
    public string id;
    public bool isRepaired;
}
*/

public class RepairableConstruction : QuestCompletionObserver, IRepairable
{

    [SerializeField] QuestSO targetQuestSO;
    [SerializeField] List<GameObject> repairedVersions = new();
    [SerializeField] List<GameObject> brokenVerions = new();

    // Если понадобится чинить отдельные здания независимо от квеста,
    // верните isRepaired в компонент и сохранение состояния здания.
    // private bool isRepaired;

    public virtual void Init()
    {
        if (targetQuestSO != null && GlobalQuestManager.Instance.IsQuestCompleted(targetQuestSO))
        {
            Repair();
        }
        else
        {
            Break();
        }
    }

    public virtual void Repair()
    {
        if (targetQuestSO == null)
        {
            Debug.Log("cant repair. no target quest assigned");
            return;
        }

        foreach (var b in repairedVersions)
        {
            b.SetActive(true);
        }

        foreach (var b in brokenVerions)
        {
            b.SetActive(false);
        }


    }

    public virtual void Break()
    {
        if (targetQuestSO == null)
        {
            Debug.Log("cant break. no target quest assigned");
            return;
        }
        foreach (var b in repairedVersions)
        {
            b.SetActive(false);
        }

        foreach (var b in brokenVerions)
        {
            b.SetActive(true);
        }

    }

    protected override void React(QuestSO questSO)
    {
        if (targetQuestSO != null && questSO.id == targetQuestSO.id)
        {
            Repair();
        }
    }
}

