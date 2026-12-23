using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Показывает подсказки в ответ на действия игрока: новая подсказка сразу заменяет предыдущую.</summary>
public class GameEventsMessagesUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject wrapper;
    [SerializeField] private TextMeshProUGUI textMessage;

    [Header("Settings")]
    [Tooltip("Длительность показа подсказки в секундах.")]
    [SerializeField] private float textShowDuration = 5f;

    [Header("LevelReachedUI")]
    [SerializeField] private LevelReachedUI levelReachedUI;

    private Coroutine messageCoroutine;

    public void Init()
    {
        HidePanel();
        levelReachedUI.Init();
    }

    private void OnEnable()
    {
        Door.DoorMessage += OnDoorMessage;
        Bonfire.BonfireMessage += ShowMessage;
        CombatItem.Broken += OnCombatItemBroken;

        CharacterLevelController.NewLevelReachedWithMessage += OnNeveLevelReached;
    }



    private void OnDisable()
    {
        Door.DoorMessage -= OnDoorMessage;
        Bonfire.BonfireMessage -= ShowMessage;
        CombatItem.Broken -= OnCombatItemBroken;

        CharacterLevelController.NewLevelReachedWithMessage -= OnNeveLevelReached;
    }

    private void OnDoorMessage(string message)
    {
        ShowMessage(message);
    }

    private void OnCombatItemBroken(CombatItem item)
    {
        if (item.Owner is not IPlayerInteractor) return;

        string itemType = item is IShield ? "Щит сломан" : "Оружие сломано";
        ShowMessage($"{itemType}: {item.GetItemData().itemSO.itemName}");
    }

    private void OnNeveLevelReached()
    {
        levelReachedUI.OnNeveLevelReached();
    }

    private void ShowMessage(string message)
    {
        StopHideTimer();
        SetMessageText(message);
        wrapper.SetActive(true);
        messageCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(textShowDuration);

        messageCoroutine = null;
        HidePanel();
    }

    public void HidePanel()
    {
        StopHideTimer();
        SetMessageText(string.Empty);
        wrapper.SetActive(false);
    }

    private void StopHideTimer()
    {
        if (messageCoroutine == null) return;

        StopCoroutine(messageCoroutine);
        messageCoroutine = null;
    }

    private void SetMessageText(string message)
    {
        textMessage.text = message;
    }
}
