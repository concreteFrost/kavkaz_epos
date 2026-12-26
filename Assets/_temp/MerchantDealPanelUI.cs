using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Полоса сделки: количество, сумма и кнопка подтверждения. Не знает, покупка это или продажа.
/// В фокусе влево и вправо меняют количество, подтверждение запускает сделку.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class MerchantDealPanelUI : MonoBehaviour, IMoveHandler, ISubmitHandler
{
    [SerializeField] private GameObject wrapper;

    [Header("Количество")]
    [Tooltip("Строка с ползунком. Скрывается, если выбирать количество не из чего.")]
    [SerializeField] private GameObject quantityRow;
    [SerializeField] private Slider quantitySlider;
    [SerializeField] private TextMeshProUGUI quantityText;

    [Header("Сделка")]
    [SerializeField] private TextMeshProUGUI totalText;
    [SerializeField] private Button dealButton;
    [SerializeField] private TextMeshProUGUI dealButtonText;
    [Tooltip("Причина отказа, например нехватка золота.")]
    [SerializeField] private TextMeshProUGUI messageText;

    [Header("Цвет суммы")]
    [SerializeField] private Color normalTotalColor = Color.white;
    [Tooltip("Цвет суммы, на которую не хватает денег.")]
    [SerializeField] private Color unavailableTotalColor = Color.red;

    private int unitPrice;
    private float availableMoney;

    /// <summary>Игрок изменил количество ползунком, крестовиной или клавишами.</summary>
    public static event Action QuantityChanged;

    /// <summary>Игрок подтвердил сделку с указанным количеством.</summary>
    public event Action<int> DealRequested;

    /// <summary>Находится ли фокус интерфейса на полосе сделки.</summary>
    public bool IsFocused =>
        EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

    /// <summary>Количество, выбранное ползунком.</summary>
    private int Quantity => Mathf.RoundToInt(quantitySlider.value);

    /// <summary>Настраивает ползунок и навигацию, подписывается на элементы управления. Вызывается один раз.</summary>
    public void Init()
    {
        quantitySlider.wholeNumbers = true;
        quantitySlider.minValue = 1;

        // Фокус управляется окном торговли, автоматическая навигация уводила бы его с полосы.
        DisableNavigation(GetComponent<Selectable>());
        DisableNavigation(quantitySlider);
        DisableNavigation(dealButton);

        quantitySlider.onValueChanged.AddListener(OnQuantityChanged);
        dealButton.onClick.AddListener(RequestDeal);
    }

    /// <summary>Показывает условия сделки и сбрасывает количество на единицу.</summary>
    /// <param name="availableMoney">Деньги того, кто платит.</param>
    public void Show(int unitPrice, int maxQuantity, float availableMoney, string actionText)
    {
        // Сначала включаем: UIButtonStyle при первом включении сам задаёт текст кнопки.
        wrapper.SetActive(true);

        this.unitPrice = unitPrice;
        this.availableMoney = availableMoney;

        // Сначала сбрасываем значение: иначе уменьшение максимума сдвинет ползунок и вызовет событие смены количества.
        quantitySlider.SetValueWithoutNotify(1);
        quantitySlider.maxValue = maxQuantity;
        quantityRow.SetActive(maxQuantity > 1);

        dealButtonText.text = actionText;
        messageText.text = string.Empty;
        UpdateTotal();
    }

    /// <summary>Скрывает полосу, когда торговать нечем.</summary>
    public void Hide() => wrapper.SetActive(false);

    /// <summary>Показывает причину отказа.</summary>
    public void ShowMessage(string message) => messageText.text = message;

    /// <summary>Сдвигает количество на указанный шаг. Ползунок сам ограничивает его допустимыми пределами.</summary>
    public void ChangeQuantity(int direction) => quantitySlider.value += direction;

    /// <summary>Меняет количество по нажатию влево и вправо, пока полоса в фокусе.</summary>
    public void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left) ChangeQuantity(-1);
        else if (eventData.moveDir == MoveDirection.Right) ChangeQuantity(1);
    }

    /// <summary>Подтверждает сделку с клавиатуры или геймпада.</summary>
    public void OnSubmit(BaseEventData eventData) => RequestDeal();

    /// <summary>Сообщает подписчикам о подтверждённой сделке.</summary>
    private void RequestDeal() => DealRequested?.Invoke(Quantity);

    /// <summary>Обновляет сумму, убирает устаревшее сообщение и оповещает о смене количества.</summary>
    private void OnQuantityChanged(float value)
    {
        messageText.text = string.Empty;
        UpdateTotal();
        QuantityChanged?.Invoke();
    }

    /// <summary>Пересчитывает сумму и выделяет её цветом, если денег не хватает.</summary>
    private void UpdateTotal()
    {
        int total = unitPrice * Quantity;

        quantityText.text = Quantity.ToString();
        totalText.text = total.ToString();
        totalText.color = total > availableMoney ? unavailableTotalColor : normalTotalColor;
    }

    /// <summary>Отключает автоматический переход фокуса с элемента.</summary>
    private static void DisableNavigation(Selectable selectable)
    {
        selectable.navigation = new Navigation { mode = Navigation.Mode.None };
    }
}
