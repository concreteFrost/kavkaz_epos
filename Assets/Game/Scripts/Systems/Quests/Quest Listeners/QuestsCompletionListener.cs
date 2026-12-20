using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Базовый класс для объектов, которые подписываются на глобальное событие завершения квеста
/// и выполняют реакцию независимо от взаимодействия с игроком.
/// </summary>
public abstract class QuestCompletionObserver : MonoBehaviour
{

    private void OnEnable()
    {
        GlobalQuestManager.QuestCompleted += OnQuestCompleted;
    }

    private void OnDisable()
    {
        GlobalQuestManager.QuestCompleted -= OnQuestCompleted;
    }

    private void OnQuestCompleted(QuestSO questSO)
    {
        React(questSO);
    }

    protected abstract void React(QuestSO questSO);
}

