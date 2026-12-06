using System;
using UnityEngine;

public class CharacterConsumeController : MonoBehaviour, IConsumptionAnimation
{
    public AnimationInfoSO ConsumptionAnimation { get; private set; }
    public bool isConsuming = false;
    BaseHumanoidAnimatorController animatorController;
    PlayerConsumableInventory inventory;
    public ConsumableData currentItem;
    public void Init(BaseHumanoidAnimatorController animatorController, PlayerConsumableInventory inventory)
    {
        this.animatorController = animatorController;
        this.inventory = inventory; 
    }


    public void StartConsume()
    {
        if (inventory.CurrentItem == null || !inventory.CurrentItem.itemSO.CanUse()) return;

        currentItem = inventory.CurrentItem;

        var consumable = (ConsumableItemSO)currentItem.itemSO;
        ConsumptionAnimation = consumable.consumableAnimation;

        if (consumable.consumableAnimation == null)
        {
            Consume();
            return;
        }

        animatorController.OverrideConsume(consumable.consumableAnimation);
        isConsuming = true;
    }

    public void StartConsumeFromContext(ConsumableData data)
    {
        if (data == null || !data.itemSO.CanUse()) return;

        currentItem = data;

        var consumable = (ConsumableItemSO)currentItem.itemSO;
        ConsumptionAnimation = consumable.consumableAnimation;

        if ( consumable.consumableAnimation == null)
        {
            Consume();
            return;
        }

        animatorController.OverrideConsume(consumable.consumableAnimation);
        isConsuming = true;
    }


    public void Consume()
    {
        inventory.UseItem(currentItem);
    }

    public void EndConsume()
    {
        isConsuming = false;
        currentItem = null;
        ConsumptionAnimation = null;
    }

  
}