using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SlotItemUI : MonoBehaviour
{
    [SerializeField] protected Image itemImage;
    [SerializeField] protected Image backgroundImage;
    [Tooltip("Показывать рамку слота, даже если в нём нет предмета.")]
    [SerializeField] private bool showBackgroundWhenEmpty;
    [SerializeField] protected TextMeshProUGUI quantityText;
    [Tooltip("Рамка количества. Отображается только вместе со счётчиком предметов.")]
    [SerializeField] private GameObject quantityFrame;
    [SerializeField] protected Image cantUseImage;

    [Tooltip("Цвет оверлея сломанного оружия или щита.")]
    [SerializeField] private Color brokenOverlayColor = new Color(1f, 0f, 0f, 0.65f);
    private Image brokenOverlay;
    private CombatItemData durabilitySource;

    protected ItemData currentItem;

    protected virtual void OnEnable()
    {
        BindDurability();
    }

    protected virtual void OnDisable()
    {
        UnbindDurability();
    }

    protected void SetItemData(ItemData data)
    {
        UnbindDurability();
        currentItem = data;
        BindDurability();
    }

    private void BindDurability()
    {
        durabilitySource = currentItem as CombatItemData;
        if (durabilitySource != null && isActiveAndEnabled)
            durabilitySource.DurabilityChanged += OnDurabilityChanged;

        OnDurabilityChanged(currentItem != null ? currentItem.durability : 100f);
    }

    private void UnbindDurability()
    {
        if (durabilitySource != null)
            durabilitySource.DurabilityChanged -= OnDurabilityChanged;
        durabilitySource = null;
    }

    protected virtual void OnDurabilityChanged(float durability)
    {
        bool isBroken = currentItem?.itemSO is CombatItemSO && durability <= 0f;
        if (isBroken && brokenOverlay == null)
        {
            var overlayObject = new GameObject("Image_BrokenOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            brokenOverlay = overlayObject.GetComponent<Image>();
            var rect = brokenOverlay.rectTransform;
            rect.SetParent(itemImage.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            brokenOverlay.raycastTarget = false;
        }

        if (brokenOverlay == null) return;

        brokenOverlay.sprite = itemImage.sprite;
        brokenOverlay.type = itemImage.type;
        brokenOverlay.preserveAspect = itemImage.preserveAspect;
        brokenOverlay.color = brokenOverlayColor;
        brokenOverlay.enabled = isBroken;
    }

    public ItemData GetItem() => currentItem;

    public void UpdateImageDate(ItemData data, CharacterStatsController statsController)
    {
        if(data == null || data.itemSO == null)
        {
            RemoveData();
            return;
        }
        cantUseImage.gameObject.SetActive(false);
        ToggleCantUseImage(false);

        var itemSo = data.itemSO;

        itemImage.enabled = true;
        backgroundImage.enabled = true;

        itemImage.sprite = data.itemSO.itemImage;
        SetItemData(data);

        backgroundImage.enabled = true;

        if (data.itemSO.IsStackable())
        {
            SetQuantityVisible(true);
            quantityText.text = currentItem.quantity.ToString();
        }
        else
        {
            SetQuantityVisible(false);
        }

        if (currentItem.itemSO is SpellProjectileSO spell)
        {
            var requiredModel = statsController.GetCurrentStatLevel(spell.requirements.statType);
            bool canUse = spell.CanEmit(requiredModel);
            ToggleCantUseImage(!canUse);
           
        }
        
    }

    public void FitToCell(Vector2 cellSize)
    {
        Vector2 baseSize = transform.localScale;
        float scaleX = cellSize.x / baseSize.x;
        float scaleY = cellSize.y / baseSize.y;

        float scale = Mathf.Min(scaleX, scaleY);

        transform.localScale = Vector3.one * (scale * 0.01f);
    }

    public Vector2 GetAnchoredPosition()
    {
        // получаем RectTransform канваса
        RectTransform canvasRect = GetComponentInParent<Canvas>().GetComponent<RectTransform>();

        // конвертируем позицию слота в локальные координаты канваса
        RectTransform slotRect = GetComponent<RectTransform>();
        Vector2 anchoredPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            slotRect.position,
            canvasRect.GetComponent<Canvas>().worldCamera,
            out anchoredPos
        );

        return anchoredPos;
    }


    protected void SetQuantityVisible(bool visible)
    {
        quantityText.enabled = visible;
        if (quantityFrame != null) quantityFrame.SetActive(visible);
    }

    public virtual void RemoveData()
    {
        SetItemData(null);
        itemImage.enabled = false;
        backgroundImage.enabled = showBackgroundWhenEmpty;
        SetQuantityVisible(false);

    }

    public void ToggleCantUseImage(bool value)
    {
        itemImage.color = value ? Color.red : Color.white;
        //cantUseImage.gameObject.SetActive(value);
    }


}
