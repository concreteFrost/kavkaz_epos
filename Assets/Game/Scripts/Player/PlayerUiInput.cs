using UnityEngine;

public class PlayerUIInput : MonoBehaviour
{
    private PlayerInputReader reader;
    [SerializeField] private PlayerUIManager manager;    

    public void Init(PlayerInputReader reader)
    {
        this.reader = reader;
    }

    private void Update()
    {
        HandleCloseUI();

        if(reader.SliderScroll != 0)
        {
            manager.ReadSliderValue(reader.SliderScroll);
            GlobalUIManager.Instance.ReadSliderValue(reader.SliderScroll);
            reader.ConsumeScroll(ref reader.SliderScroll);
        }

        if (reader.HideContextPressed)
        {
            manager.HideAdditionalPanels(GameStateManager.Instance.CurrentState);
            reader.Consume(ref reader.HideContextPressed);
        }

        if (reader.ChangeUISection != 0)
        {
            int value = Mathf.RoundToInt(reader.ChangeUISection);
         
            manager.ChangeInventorySection(value);
            reader.ConsumeScroll(ref reader.ChangeUISection);     
        }
    }

    private void HandleCloseUI()
    {
        if (!reader.SwitchToGamePressed) return;

        reader.Consume(ref reader.SwitchToGamePressed);
        if (GlobalUIManager.Instance.TryStepBack()) return;

        GameStateManager.Instance.SetState(GameState.Game);
       
    }



}