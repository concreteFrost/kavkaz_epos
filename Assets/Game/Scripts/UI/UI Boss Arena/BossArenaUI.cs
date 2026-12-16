using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossArenaUI : MonoBehaviour
{
    [SerializeField] GameObject wrapper;
    [SerializeField] Slider slider_BossHealth;
    [SerializeField] TextMeshProUGUI text_bossName;

    private bool battleActive;
    private bool gameplayVisible;

    public void ShowPanel(string bossName, float bossMaxHealth)
    {
        battleActive = true;

        slider_BossHealth.maxValue = bossMaxHealth;
        slider_BossHealth.value = bossMaxHealth;

        text_bossName.text = bossName;
        RefreshVisibility();
    }

    public void HidePanel()
    {
        battleActive = false;
        RefreshVisibility();
    }

    public void SetGameState(GameState state)
    {
        gameplayVisible = state == GameState.Game || state == GameState.ContextMenu;
        RefreshVisibility();
    }

    public void UpdateHealthSlider(float currentHealth)
    {
        slider_BossHealth.value = currentHealth;
    }

    private void RefreshVisibility()
    {
        wrapper.SetActive(battleActive && gameplayVisible);
    }
}
