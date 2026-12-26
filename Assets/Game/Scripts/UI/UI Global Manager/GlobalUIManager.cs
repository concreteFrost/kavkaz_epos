using System;
using UnityEngine;

public class GlobalUIManager : MonoBehaviour
{
    [SerializeField] private BonfirePanelUI bonfirePanelUI;
    [SerializeField] private PlayerLootPanelUI lootPanelUI;
    [Tooltip("Панель игровых сообщений в общем интерфейсе уведомлений.")]
    [SerializeField] private GameEventsMessagesUI eventMessagesUI;
    [SerializeField] private ScreenFaderUI screenFaderUI;

    [SerializeField] private WeaponUpgradeStationUI weaponUpgraderStationUI;
    [SerializeField] private MerchantUI merchantUI;
    [SerializeField] private GameMenuUI gameMenuUI;

    [SerializeField] private BossArenaUI bossAreaUI;

    public static Action<bool> UiToggled;

    public static GlobalUIManager Instance;


    private void OnEnable()
    {
        GameStateManager.GameStateChanged += OnGameStateChanged;
        WeaponUpgradeStation.StationInteracted += OnWeaponStationInteracted;
        MerchantController.MerchantInteracted += OnMerchantInteracted;
        Bonfire.BonfireInteracted += OnBonfireInteracted;
        BossArenaController.AreaEntered += OnBossAreaEntered;
        BossArenaController.BossHealthUpdated += OnBossHealthUpdated;
        BossArenaController.BossFinished += OnBossFinished;
    }

    private void OnBossFinished()
    {
        bossAreaUI.HidePanel();
    }

    private void OnBossHealthUpdated(float obj)
    {
        bossAreaUI.UpdateHealthSlider(obj);
    }

    private void OnBossAreaEntered(string arg1, float arg2)
    {
        bossAreaUI.ShowPanel(arg1, arg2);
    }

    private void OnDisable()
    {
        GameStateManager.GameStateChanged -= OnGameStateChanged;
        WeaponUpgradeStation.StationInteracted -= OnWeaponStationInteracted;
        MerchantController.MerchantInteracted -= OnMerchantInteracted;
        Bonfire.BonfireInteracted -= OnBonfireInteracted;

        BossArenaController.AreaEntered -= OnBossAreaEntered;
        BossArenaController.BossHealthUpdated -= OnBossHealthUpdated;
        BossArenaController.BossFinished -= OnBossFinished;
        bossAreaUI.HidePanel();
    }

    private void OnWeaponStationInteracted(WeaponUpgradeStation station, IPlayerInteractor interactor)
    {
        GameStateManager.Instance.SetState(GameState.ContextMenu);
        weaponUpgraderStationUI.Show(station, interactor);
    }

    /// <summary>Открывает окно торговли и переводит игру в режим меню.</summary>
    private void OnMerchantInteracted(MerchantController merchant, IPlayerInteractor interactor)
    {
        if (merchantUI == null)
        {
            Debug.LogError("В GlobalUIManager не назначено окно торговли.", this);
            return;
        }

        GameStateManager.Instance.SetState(GameState.ContextMenu);
        merchantUI.Show(merchant, interactor);
        UiToggled?.Invoke(true);
    }

    private void OnBonfireInteracted(string text)
    {
        GameStateManager.Instance.SetState(GameState.ContextMenu);
        bonfirePanelUI.ToggleMainPanel(true);

    }


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {

            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        lootPanelUI.Init();
        eventMessagesUI.Init();
        if (merchantUI != null) merchantUI.Init();
        CloseAllPanels();
        bossAreaUI.HidePanel();
        OnGameStateChanged(GameStateManager.Instance.CurrentState);
    }


    private void OnGameStateChanged(GameState state)
    {
        bossAreaUI.SetGameState(state);
        if (state == GameState.Game)
            eventMessagesUI.HidePanel();

        if (state == GameState.Game || state == GameState.Transition)
        {
            SetCursorState(false);
            CloseAllPanels();
            return;
        }
    }

    private void CloseAllPanels()
    {
        bonfirePanelUI.HideAllPanels();
        weaponUpgraderStationUI.Close();
        if (merchantUI != null) merchantUI.Close();
        gameMenuUI.ToggleMenuOptions(false);
    }

    /// <summary>Делает шаг назад внутри открытого окна.</summary>
    /// <returns>False, если шагать некуда и можно возвращаться в игру.</returns>
    public bool TryStepBack() => merchantUI != null && merchantUI.TryStepBack();

    /// <summary>Передаёт открытому окну ввод крестовины геймпада.</summary>
    public void ReadSliderValue(float value)
    {
        if (merchantUI != null) merchantUI.ChangeQuantity(value > 0 ? 1 : -1);
    }

    public void OpenMenuPanel()
    {
        GameStateManager.Instance.SetState(GameState.ContextMenu);
        gameMenuUI.ToggleMenuOptions(true);
        UiToggled?.Invoke(true);
    }

    public void RegisterLevelControllerAction(Action openLevelController)
    {
        gameMenuUI.SetLevelControllerAction(openLevelController);
    }

    public void UnregisterLevelControllerAction(Action openLevelController)
    {
        gameMenuUI.RemoveLevelControllerAction(openLevelController);
    }

    private void SetCursorState(bool visible)
    {
        Cursor.visible = visible;
        Cursor.lockState = visible
            ? CursorLockMode.None
            : CursorLockMode.Locked;
    }
}
