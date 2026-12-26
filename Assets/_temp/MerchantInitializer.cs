using UnityEngine;

// ТОЛЬКО ДЛЯ ТЕСТА в сценах без LevelManager. Потом удалить.
public class MerchantInitializer : MonoBehaviour
{
    private void Start()
    {
        foreach (var merchant in FindObjectsByType<MerchantController>(FindObjectsSortMode.None))
        {
            merchant.Init();
        }
    }
}
