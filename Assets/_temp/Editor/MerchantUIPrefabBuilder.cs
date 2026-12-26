using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// ВРЕМЕННЫЙ сборщик окна торговли. Копирует раскладку инвентаря игрока, заменяет быстрые слоты полосой сделки
/// и подключает окно к UICore. Префабы инвентаря и игрока не меняет. После сборки скрипт можно удалить.
/// </summary>
public static class MerchantUIPrefabBuilder
{
    private const string MenuPath = "Tools/Кавказский эпос/Собрать окно торговли";
    private const string DialogTitle = "Окно торговли";

    private const string PlayerPrefabPath = "Assets/Game/Prefabs/Core/PlayerCharacter_prefab.prefab";
    private const string UICorePrefabPath = "Assets/Game/Prefabs/Core/UICore_prefab.prefab";
    private const string MoneyPrefabPath = "Assets/Game/Prefabs/UI/Player UI Components/PlayerMoneyUI_prefab.prefab";
    private const string ButtonPrefabPath = "Assets/Game/Prefabs/UI/Buttons/ButtonGeneric_prefab.prefab";

    private const string MerchantPrefabPath = "Assets/_temp/MerchantUI_prefab.prefab";
    private const string DescriptionPrefabPath = "Assets/_temp/PanelItemDescription_prefab.prefab";

    private const float Padding = 12f;
    private const float QuantityRowHeight = 30f;
    private const float QuantityLabelWidth = 80f;
    private const float QuantityTextWidth = 45f;
    private const float SliderHeight = 20f;
    private const float DealRowHeight = 38f;
    private const float TotalLabelWidth = 60f;
    private const float DealButtonWidth = 160f;
    private const float MoneyWidth = 230f;
    private const float NameFontSize = 18f;
    private const float RowFontSize = 15f;

    private static readonly Color SliderBackgroundColor = new Color(0.24f, 0.24f, 0.24f);

    /// <summary>Собирает префабы и подключает окно к UICore.</summary>
    [MenuItem(MenuPath)]
    private static void Build()
    {
        bool alreadyBuilt = AssetDatabase.LoadAssetAtPath<GameObject>(MerchantPrefabPath) != null;
        if (alreadyBuilt && !EditorUtility.DisplayDialog(DialogTitle,
                "Окно уже собрано. Пересобрать его? Ручные правки префаба пропадут.", "Пересобрать", "Отмена"))
            return;

        Scene scene = EditorSceneManager.NewPreviewScene();
        GameObject merchantPrefab;

        try
        {
            merchantPrefab = BuildMerchantPrefab(scene);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        AttachToUICore(merchantPrefab);
        AssetDatabase.SaveAssets();

        EditorGUIUtility.PingObject(merchantPrefab);
        Debug.Log($"Окно торговли собрано: {MerchantPrefabPath}. Подключено к {UICorePrefabPath}.", merchantPrefab);
    }

    /// <summary>Запрещает сборку в режиме игры.</summary>
    [MenuItem(MenuPath, true)]
    private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

    #region Merchant Window

    /// <summary>Собирает окно во временной сцене и сохраняет его префабом.</summary>
    private static GameObject BuildMerchantPrefab(Scene scene)
    {
        GameObject player = LoadPrefab(PlayerPrefabPath);
        var inventoryUI = Require(player.GetComponentInChildren<PlayerInventoryUI>(true), nameof(PlayerInventoryUI));
        var sourceDescription = Require(player.GetComponentInChildren<ItemDescriptionPanelUI>(true), nameof(ItemDescriptionPanelUI));
        var sourceStats = Require(player.GetComponentInChildren<ItemStatsPanelUI>(true), nameof(ItemStatsPanelUI));

        var source = new SerializedObject(inventoryUI);
        Transform sourceRoot = GetReference<GameObject>(source, "mainWrapper").transform;

        var root = new GameObject("MerchantUI", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(root, scene);
        Stretch((RectTransform)root.transform);

        GameObject window = Object.Instantiate(sourceRoot.gameObject, root.transform, false);
        window.name = "Merchant_Wrapper";
        window.SetActive(true);
        Transform windowRoot = window.transform;

        // Все ссылки находим до изменения иерархии: соответствие ищется по порядку дочерних объектов.
        var grid = Require(Remap(GetReference<Transform>(source, "cellsContainer"), sourceRoot, windowRoot).GetComponent<GridLayoutGroup>(), "сетка предметов");
        ScrollRect scrollRect = Remap(GetReference<ScrollRect>(source, "scrollRect"), sourceRoot, windowRoot);
        Transform equipment = Remap(GetReference<Transform>(source, "weaponCellsContainer"), sourceRoot, windowRoot);
        Transform footer = Remap(GetReference<Transform>(source, "quickSlotsContainer"), sourceRoot, windowRoot);
        Transform header = Remap(GetReference<Button>(source, "weaponsSectionBtn"), sourceRoot, windowRoot).transform.parent;
        var textTemplate = GetReference<TextMeshProUGUI>(new SerializedObject(sourceDescription), "itemNameText");

        ItemDescriptionPanelUI description = BuildDescriptionPanel(sourceDescription, sourceStats, sourceRoot, windowRoot);

        RemoveEquipmentColumn((RectTransform)windowRoot, (RectTransform)equipment);
        BuildHeader(header, textTemplate, out TextMeshProUGUI nameText, out TextMeshProUGUI balanceText);
        MerchantDealPanelUI dealPanel = BuildDealPanel(footer, scrollRect, textTemplate);

        var merchantUI = new SerializedObject(root.AddComponent<MerchantUI>());
        SetReference(merchantUI, "wrapper", window);
        SetReference(merchantUI, "merchantNameText", nameText);
        SetReference(merchantUI, "balanceText", balanceText);
        SetReference(merchantUI, "cellPrefab", GetReference<GameObject>(source, "itemCellPrefab").GetComponent<InventoryItemUI>());
        SetReference(merchantUI, "grid", grid);
        SetReference(merchantUI, "scrollRect", scrollRect);
        SetReference(merchantUI, "descriptionPanel", description);
        SetReference(merchantUI, "dealPanel", dealPanel);
        merchantUI.ApplyModifiedPropertiesWithoutUndo();

        SetLayer(root.transform, window.layer);
        return SavePrefab(root, MerchantPrefabPath);
    }

    /// <summary>Убирает колонку экипировки и сужает окно на её ширину.</summary>
    private static void RemoveEquipmentColumn(RectTransform window, RectTransform equipment)
    {
        window.sizeDelta -= new Vector2(equipment.sizeDelta.x, 0f);
        Object.DestroyImmediate(equipment.gameObject);
    }

    /// <summary>Заменяет кнопки разделов названием торговца и балансом игрока.</summary>
    private static void BuildHeader(Transform header, TextMeshProUGUI textTemplate, out TextMeshProUGUI nameText, out TextMeshProUGUI balanceText)
    {
        ClearChildren(header);
        Object.DestroyImmediate(header.GetComponent<GridLayoutGroup>());

        nameText = CreateText(textTemplate, header, "Text_MerchantName", "Торговец", TextAlignmentOptions.Left, NameFontSize);
        Place(nameText.rectTransform, Vector2.zero, Vector2.one, new Vector2(Padding, 0f), new Vector2(-MoneyWidth - Padding, 0f));

        var money = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(MoneyPrefabPath), header);
        Place((RectTransform)money.transform, new Vector2(1f, 0f), Vector2.one, new Vector2(-MoneyWidth, 0f), Vector2.zero);
        balanceText = Require(money.GetComponentInChildren<TextMeshProUGUI>(true), "текст баланса");
    }

    #endregion

    #region Description Panel

    /// <summary>Сохраняет панель описания отдельным префабом и ставит его экземпляр на прежнее место в окне.</summary>
    private static ItemDescriptionPanelUI BuildDescriptionPanel(
        ItemDescriptionPanelUI sourceDescription, ItemStatsPanelUI sourceStats, Transform sourceRoot, Transform windowRoot)
    {
        GameObject sourcePanel = GetReference<GameObject>(new SerializedObject(sourceDescription), "wrapper");
        Transform panel = Remap(sourcePanel.transform, sourceRoot, windowRoot);

        // В префабе игрока эти компоненты лежат отдельно от панели, здесь они становятся её частью.
        ItemStatsPanelUI stats = CopyComponent(sourceStats, panel.gameObject, sourceRoot, windowRoot);
        ItemDescriptionPanelUI description = CopyComponent(sourceDescription, panel.gameObject, sourceRoot, windowRoot);

        var serializedDescription = new SerializedObject(description);
        SetReference(serializedDescription, "itemStatPanel", stats);
        serializedDescription.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = SavePrefab(panel.gameObject, DescriptionPrefabPath);

        Transform parent = panel.parent;
        int siblingIndex = panel.GetSiblingIndex();
        Object.DestroyImmediate(panel.gameObject);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.SetSiblingIndex(siblingIndex);
        return instance.GetComponent<ItemDescriptionPanelUI>();
    }

    #endregion

    #region Deal Panel

    /// <summary>Собирает полосу сделки на месте быстрых слотов.</summary>
    private static MerchantDealPanelUI BuildDealPanel(Transform footer, ScrollRect scrollRect, TextMeshProUGUI textTemplate)
    {
        ClearChildren(footer);
        Object.DestroyImmediate(footer.GetComponent<GridLayoutGroup>());
        footer.name = "Panel_Deal";

        RectTransform content = CreateRect(footer, "Deal_Content");
        Place(content, Vector2.zero, Vector2.one, Vector2.one * Padding, Vector2.one * -Padding);

        RectTransform quantityRow = CreateRect(content, "Panel_Quantity");
        PlaceTopRow(quantityRow);

        TextMeshProUGUI quantityLabel = CreateText(textTemplate, quantityRow, "Label_Quantity", "Кол-во", TextAlignmentOptions.Left, RowFontSize);
        Place(quantityLabel.rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(QuantityLabelWidth, 0f));

        TextMeshProUGUI quantityText = CreateText(textTemplate, quantityRow, "Text_Quantity", "1", TextAlignmentOptions.Right, RowFontSize);
        Place(quantityText.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-QuantityTextWidth, 0f), Vector2.zero);

        Slider slider = CreateSlider(quantityRow, scrollRect, textTemplate.color);

        // Сообщение занимает место ползунка: при нехватке денег он всегда скрыт.
        TextMeshProUGUI messageText = CreateText(textTemplate, content, "Text_Message", string.Empty, TextAlignmentOptions.Left, RowFontSize);
        PlaceTopRow(messageText.rectTransform);

        TextMeshProUGUI totalLabel = CreateText(textTemplate, content, "Label_Total", "Цена:", TextAlignmentOptions.Left, RowFontSize);
        Place(totalLabel.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(TotalLabelWidth, DealRowHeight));

        TextMeshProUGUI totalText = CreateText(textTemplate, content, "Text_Total", "0", TextAlignmentOptions.Left, NameFontSize);
        Place(totalText.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(TotalLabelWidth, 0f), new Vector2(-DealButtonWidth, DealRowHeight));

        Button button = CreateDealButton(content, out TextMeshProUGUI buttonText);

        // Когда полоса в фокусе, подсвечивается кнопка: так видно, что сделает подтверждение.
        var selectable = footer.gameObject.AddComponent<Selectable>();
        selectable.targetGraphic = button.targetGraphic;

        var buttonStyle = new SerializedObject(button.GetComponent<UIButtonStyle>());
        var panelStyle = new SerializedObject(footer.gameObject.AddComponent<UISelectableStyle>());
        SetReference(panelStyle, "style", GetReference<Object>(buttonStyle, "style"));
        panelStyle.ApplyModifiedPropertiesWithoutUndo();

        var dealPanel = footer.gameObject.AddComponent<MerchantDealPanelUI>();
        var serializedPanel = new SerializedObject(dealPanel);
        SetReference(serializedPanel, "wrapper", content.gameObject);
        SetReference(serializedPanel, "quantityRow", quantityRow.gameObject);
        SetReference(serializedPanel, "quantitySlider", slider);
        SetReference(serializedPanel, "quantityText", quantityText);
        SetReference(serializedPanel, "totalText", totalText);
        SetReference(serializedPanel, "dealButton", button);
        SetReference(serializedPanel, "dealButtonText", buttonText);
        SetReference(serializedPanel, "messageText", messageText);
        FindProperty(serializedPanel, "normalTotalColor").colorValue = textTemplate.color;
        serializedPanel.ApplyModifiedPropertiesWithoutUndo();

        return dealPanel;
    }

    /// <summary>Создаёт ползунок количества в материалах полосы прокрутки инвентаря.</summary>
    private static Slider CreateSlider(Transform parent, ScrollRect scrollRect, Color accentColor)
    {
        Scrollbar scrollbar = Require(scrollRect.verticalScrollbar, "полоса прокрутки");
        Sprite handleSprite = scrollbar.handleRect.GetComponent<Image>().sprite;

        GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources
        {
            background = scrollbar.GetComponent<Image>().sprite,
            standard = handleSprite,
            knob = handleSprite
        });
        sliderObject.name = "Slider_Quantity";
        sliderObject.transform.SetParent(parent, false);

        Place((RectTransform)sliderObject.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(QuantityLabelWidth, -SliderHeight / 2f), new Vector2(-QuantityTextWidth, SliderHeight / 2f));

        var slider = sliderObject.GetComponent<Slider>();
        Require(sliderObject.transform.Find("Background"), "фон ползунка").GetComponent<Image>().color = SliderBackgroundColor;
        slider.fillRect.GetComponent<Image>().color = accentColor;
        slider.handleRect.GetComponent<Image>().color = accentColor;
        slider.wholeNumbers = true;
        slider.minValue = 1f;
        slider.maxValue = 10f;
        return slider;
    }

    /// <summary>Создаёт кнопку сделки из общего префаба кнопки.</summary>
    private static Button CreateDealButton(Transform parent, out TextMeshProUGUI buttonText)
    {
        var buttonObject = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(ButtonPrefabPath), parent);
        buttonObject.name = "Button_Deal";
        Place((RectTransform)buttonObject.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-DealButtonWidth, 0f), new Vector2(0f, DealRowHeight));

        var style = new SerializedObject(Require(buttonObject.GetComponent<UIButtonStyle>(), nameof(UIButtonStyle)));
        FindProperty(style, "labelText").stringValue = "Купить";
        style.ApplyModifiedPropertiesWithoutUndo();

        buttonText = Require(buttonObject.GetComponentInChildren<TextMeshProUGUI>(true), "текст кнопки");
        return buttonObject.GetComponent<Button>();
    }

    #endregion

    #region UICore

    /// <summary>Добавляет окно в UICore, если его там нет, и назначает его в GlobalUIManager.</summary>
    private static void AttachToUICore(GameObject merchantPrefab)
    {
        GameObject core = PrefabUtility.LoadPrefabContents(UICorePrefabPath);

        try
        {
            var manager = Require(core.GetComponentInChildren<GlobalUIManager>(true), nameof(GlobalUIManager));
            var merchantUI = core.GetComponentInChildren<MerchantUI>(true);

            if (merchantUI == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(merchantPrefab, manager.transform);
                // Первым, чтобы уведомления и подобранная добыча рисовались поверх окна.
                instance.transform.SetAsFirstSibling();
                merchantUI = instance.GetComponent<MerchantUI>();
            }

            var serializedManager = new SerializedObject(manager);
            SetReference(serializedManager, "merchantUI", merchantUI);
            serializedManager.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(core, UICorePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(core);
        }
    }

    #endregion

    #region Copy Helpers

    /// <summary>Копирует компонент на другой объект и переводит его ссылки внутрь копии окна.</summary>
    private static T CopyComponent<T>(T source, GameObject target, Transform sourceRoot, Transform targetRoot) where T : Component
    {
        T copy = target.AddComponent<T>();
        var from = new SerializedObject(source);
        var to = new SerializedObject(copy);

        SerializedProperty property = from.GetIterator();
        bool enterChildren = true;

        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (property.propertyPath == "m_Script") continue;

            to.CopyFromSerializedProperty(property);

            if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue != null)
                to.FindProperty(property.propertyPath).objectReferenceValue = Remap(property.objectReferenceValue, sourceRoot, targetRoot);
        }

        to.ApplyModifiedPropertiesWithoutUndo();
        return copy;
    }

    /// <summary>Находит в копии окна объект, соответствующий исходному. Ссылки за пределы окна возвращает без изменений.</summary>
    private static T Remap<T>(T value, Transform sourceRoot, Transform targetRoot) where T : Object
    {
        Transform source = value is GameObject gameObject ? gameObject.transform : (value as Component)?.transform;
        if (source == null || !source.IsChildOf(sourceRoot)) return value;

        Transform target = FindCounterpart(source, sourceRoot, targetRoot);
        Object result = value is GameObject ? target.gameObject : (Object)target.GetComponent(value.GetType());
        return Require((T)result, source.name);
    }

    /// <summary>Проходит в копии тот же путь по порядковым номерам дочерних объектов.</summary>
    private static Transform FindCounterpart(Transform source, Transform sourceRoot, Transform targetRoot)
    {
        if (source == sourceRoot) return targetRoot;

        return FindCounterpart(source.parent, sourceRoot, targetRoot).GetChild(source.GetSiblingIndex());
    }

    #endregion

    #region Layout Helpers

    /// <summary>Создаёт текст с тем же шрифтом и цветом, что у образца.</summary>
    private static TextMeshProUGUI CreateText(
        TextMeshProUGUI template, Transform parent, string name, string text, TextAlignmentOptions alignment, float fontSize)
    {
        TextMeshProUGUI result = Object.Instantiate(template, parent, false);
        result.name = name;
        result.text = text;
        result.alignment = alignment;
        result.fontSize = fontSize;
        result.raycastTarget = false;
        return result;
    }

    /// <summary>Создаёт пустой объект интерфейса.</summary>
    private static RectTransform CreateRect(Transform parent, string name)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return (RectTransform)gameObject.transform;
    }

    /// <summary>Задаёт якоря и отступы от них.</summary>
    private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    /// <summary>Размещает элемент верхней строкой полосы сделки.</summary>
    private static void PlaceTopRow(RectTransform rect) =>
        Place(rect, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -QuantityRowHeight), Vector2.zero);

    /// <summary>Растягивает элемент на весь родительский объект.</summary>
    private static void Stretch(RectTransform rect) =>
        Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

    /// <summary>Удаляет все дочерние объекты.</summary>
    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
    }

    /// <summary>Назначает слой объекту и всем дочерним.</summary>
    private static void SetLayer(Transform root, int layer)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    #endregion

    #region Asset Helpers

    /// <summary>Загружает префаб или останавливает сборку с понятной ошибкой.</summary>
    private static GameObject LoadPrefab(string path) => Require(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);

    /// <summary>Сохраняет объект префабом или останавливает сборку.</summary>
    private static GameObject SavePrefab(GameObject gameObject, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(gameObject, path, out bool success);
        if (!success) throw new InvalidOperationException($"Не удалось сохранить префаб {path}.");

        return prefab;
    }

    /// <summary>Возвращает сериализованное поле или останавливает сборку, если его переименовали.</summary>
    private static SerializedProperty FindProperty(SerializedObject target, string name) =>
        target.FindProperty(name) ?? throw new InvalidOperationException($"Поле {name} не найдено в {target.targetObject.GetType().Name}.");

    /// <summary>Читает назначенную ссылку из сериализованного поля.</summary>
    private static T GetReference<T>(SerializedObject source, string name) where T : Object =>
        Require(FindProperty(source, name).objectReferenceValue as T, name);

    /// <summary>Записывает ссылку в сериализованное поле.</summary>
    private static void SetReference(SerializedObject target, string name, Object value) =>
        FindProperty(target, name).objectReferenceValue = Require(value, name);

    /// <summary>Останавливает сборку, если нужный объект не найден.</summary>
    private static T Require<T>(T value, string name) where T : Object
    {
        if (value == null) throw new InvalidOperationException($"Сборка окна торговли: не найдено «{name}».");

        return value;
    }

    #endregion
}
