using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Показывает по одному уведомления, которые занимают одно и то же место на экране.</summary>
public class NotificationQueueUI : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Пауза между уведомлениями в секундах.")]
    [SerializeField] private float delayBetweenNotifications = 0.5f;

    private readonly Queue<IEnumerator> notifications = new();

    private Coroutine queueCoroutine;

    private void OnDisable()
    {
        // Отключение объекта прерывает корутину, поэтому сбрасываем очередь вместе с ней.
        StopAllCoroutines();
        notifications.Clear();
        queueCoroutine = null;
    }

    /// <summary>Ставит в очередь показ уведомления; он считается завершённым, когда завершится корутина.</summary>
    public void Enqueue(IEnumerator showNotification)
    {
        notifications.Enqueue(showNotification);
        queueCoroutine ??= StartCoroutine(ProcessQueue());
    }

    private IEnumerator ProcessQueue()
    {
        while (notifications.Count > 0)
        {
            yield return notifications.Dequeue();
            yield return new WaitForSeconds(delayBetweenNotifications);
        }

        queueCoroutine = null;
    }
}
