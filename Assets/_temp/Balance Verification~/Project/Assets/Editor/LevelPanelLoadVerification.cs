using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class LevelPanelLoadVerification
{
    private static int checks;

    public static void Run()
    {
        try
        {
            var menuObject = NewObject("Меню");
            var menu = menuObject.AddComponent<GameMenuUI>();
            var click = NewObject("Кнопка персонажа").AddComponent<Button>();
            Set(menu, "levelControllerBtn", click);
            Set(menu, "quitToMainMenuBtn", NewObject("Выход").AddComponent<Button>());
            Set(menu, "gameSettingsBtn", NewObject("Настройки").AddComponent<Button>());
            Call(menu, "Awake");
            var global = NewObject("Общий интерфейс").AddComponent<GlobalUIManager>();
            Set(global, "gameMenuUI", menu);
            GlobalUIManager.Instance = global;

            int opened = 0;
            global.RegisterLevelControllerAction(() => opened++);
            click.onClick.Invoke();
            Require(opened == 1, "Кнопка открывает панель при первом запуске");

            var panel = NewObject("Панель характеристик").AddComponent<PlayerLevelControllerUI>();
            var wrapper = NewObject("Содержимое панели");
            Set(panel, "wrapper", wrapper);
            var level = NewObject("Уровень персонажа").AddComponent<CharacterLevelController>();
            level.levelData = new CharacterLevelData();
            Set(panel, "levelController", level);
            var upgrade = NewObject("Подтверждение улучшения").AddComponent<StatsUpgraderPanelUI>();
            Set(upgrade, "characterLevelText", NewObject("Уровень").AddComponent<TextMeshProUGUI>());
            Set(upgrade, "unspentPointsText", NewObject("Очки").AddComponent<TextMeshProUGUI>());
            Set(upgrade, "upgradeBtn", NewObject("Улучшить").AddComponent<Button>());
            Set(panel, "upgraderPanelUI", upgrade);

            var previous = NewObject("Первый игрок").AddComponent<PlayerUIManager>();
            Set(previous, "levelControllerUI", panel);
            global.RegisterLevelControllerAction(OpenAction(previous));
            for (int load = 1; load <= 3; load++)
            {
                var current = NewObject("Игрок после загрузки " + load).AddComponent<PlayerUIManager>();
                Set(current, "levelControllerUI", panel);
                global.RegisterLevelControllerAction(OpenAction(current));
                Call(previous, "OnDestroy");
                wrapper.SetActive(false);
                click.onClick.Invoke();
                Require(wrapper.activeSelf, "Удаление прежнего игрока не мешает открытию после загрузки " + load);
                previous = current;
            }
            Call(previous, "OnDestroy");
            wrapper.SetActive(false);
            click.onClick.Invoke();
            Require(!wrapper.activeSelf, "Удаление владельца снимает его обработчик");
            GlobalUIManager.Instance = null;
            File.WriteAllText(Path.Combine(Application.dataPath, "../../LevelPanelResults.txt"), "Успешных проверок: " + checks);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(Application.dataPath, "../../LevelPanelResults.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static GameObject NewObject(string name)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.SetActive(false);
        return obj;
    }

    private static Action OpenAction(PlayerUIManager manager) =>
        (Action)Delegate.CreateDelegate(typeof(Action), manager, typeof(PlayerUIManager).GetMethod("OpenLevelController", BindingFlags.Instance | BindingFlags.NonPublic));
    private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
    private static void Call(object obj, string name) => obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, null);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log(message);
    }
}
