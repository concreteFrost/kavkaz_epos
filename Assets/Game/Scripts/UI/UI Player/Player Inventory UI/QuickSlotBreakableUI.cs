using UnityEngine;
using UnityEngine.UI;

public class QuickSlotBreakableUI : SlotItemUI
{
    [SerializeField] Slider breakdownSlider;

    public void UpdateWeaponData(ItemSO data, IBreakable weapon)
    {

        itemImage.enabled = true;
        backgroundImage.enabled = true;

        breakdownSlider.maxValue = 100f;

        itemImage.sprite = data.itemImage;
        ToggleCantUseImage(false);
        SetItemData((weapon as ICombatItem)?.GetItemData());
        
        backgroundImage.enabled = true;

        if (!breakdownSlider.gameObject.activeInHierarchy)
        {
            breakdownSlider.gameObject.SetActive(true);  
        }

        

        SetQuantityVisible(false);
        cantUseImage.enabled = false;


    }

    protected override void OnDurabilityChanged(float durability)
    {
        base.OnDurabilityChanged(durability);
        breakdownSlider.value = durability;
    }

    public override void RemoveData()
    {
        base.RemoveData();

        breakdownSlider.gameObject.SetActive(false);
    }

  
}
