using System.Collections.Generic;
using UnityEngine;

/// <summary>Набор товаров торговца: стартовый или выдаваемый за квест.</summary>
[CreateAssetMenu(fileName = "merchant_goods_", menuName = ScriptablePaths.ITEMS_PATH + "/Merchant Goods")]
public class MerchantGoodsSO : ScriptableObject
{
    public List<ItemData> goods = new();
}