using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Показывает уведомления о заданиях через общую очередь верхних уведомлений.</summary>
public class QuestInfoUpdatedUI : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Панель уведомления о задании.")]
    [SerializeField] private GameObject wrapper;
    [Tooltip("Текст уведомления о задании.")]
    [SerializeField] private TextMeshProUGUI textMessage;

    [Tooltip("Общая очередь верхних уведомлений.")]
    [SerializeField] private NotificationQueueUI notificationQueue;

    [Header("Settings")]
    [Tooltip("Длительность показа уведомления в секундах.")]
    [SerializeField] private float textShowDuration = 5f;

    private void OnEnable()
    {
        HidePanel();

        QuestNpcDialogueController.QuestStarted += OnQuestStarted;
        GlobalQuestManager.QuestCompleted += OnQuestCompleted;
    }

    private void OnDisable()
    {
        QuestNpcDialogueController.QuestStarted -= OnQuestStarted;
        GlobalQuestManager.QuestCompleted -= OnQuestCompleted;
    }

    private void OnQuestStarted(string questName)
    {
        notificationQueue.Enqueue(ShowMessage($"Новое задание:\n{questName}"));
    }

    private void OnQuestCompleted(QuestSO quest)
    {
        notificationQueue.Enqueue(ShowMessage($"Завершено\n{quest.questName}"));
    }

    private IEnumerator ShowMessage(string message)
    {
        textMessage.text = message;
        wrapper.SetActive(true);

        yield return new WaitForSeconds(textShowDuration);

        HidePanel();
    }

    private void HidePanel()
    {
        textMessage.text = string.Empty;
        wrapper.SetActive(false);
    }
}
