using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class LevelPanelProbe
{
    [MenuItem("Tools/Diagnostics/Inspect Level Panel %F9")]
    public static void Capture()
    {
        var text = new StringBuilder();
        text.AppendLine("Режим игры: " + EditorApplication.isPlaying);
        text.AppendLine("Состояние игры: " + GameStateManager.Instance?.CurrentState);
        text.AppendLine("Активных систем событий: " + UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length);
        foreach (var menu in Resources.FindObjectsOfTypeAll<GameMenuUI>())
        {
            if (!menu.gameObject.scene.IsValid()) continue;
            text.AppendLine("Меню: " + menu.GetInstanceID() + " активно: " + menu.gameObject.activeInHierarchy);
            var action = Read<Action>(menu, "openLevelController");
            text.AppendLine("Обработчик: " + (action == null ? "отсутствует" : action.Target + " / " + action.Method));
            var button = Read<Button>(menu, "levelControllerBtn");
            text.AppendLine("Кнопка: " + button.name + " активна: " + button.gameObject.activeInHierarchy + " доступна: " + button.IsInteractable());
            if (EventSystem.current != null)
            {
                var camera = button.GetComponentInParent<Canvas>().worldCamera;
                var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(camera, button.transform.position) };
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                foreach (var hit in hits) text.AppendLine("Под курсором кнопки: " + hit.gameObject.name);
            }
        }
        foreach (var panel in Resources.FindObjectsOfTypeAll<PlayerLevelControllerUI>())
        {
            if (!panel.gameObject.scene.IsValid()) continue;
            text.AppendLine("Панель: " + panel.GetInstanceID() + " открыта: " + panel.IsOpened());
        }
        var locator = GameRunner.Instance?.Player?.serviceLocator;
        if (locator != null)
        {
            var reader = Read<PlayerInputReader>(locator, "inputReader");
            text.AppendLine("Ввод Player: " + reader.controls?.Player.enabled + " UI: " + reader.controls?.UI.enabled);
        }
        var folder = Path.Combine(Application.dataPath, "_temp/Level Panel Verification~");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "Snapshot.txt"), text.ToString());
        Debug.Log("Состояние панели персонажа записано во временный отчёт.");
    }

    private static T Read<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
}
