using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BossArenaState
{
    public string arenaId;
    public bool wasActivated;
    public bool bossKilled;
}

/// <summary>Управляет началом и завершением битвы, созданием босса и блокировкой арены.</summary>
public class BossArenaController : MonoBehaviour
{
    private PlayerManager player;
    private BossArenaActivator activator;
    private bool battleActive;
    private static int activeBattleCount;
    public static bool IsBattleActive => activeBattleCount > 0;
    private QuestCompletionTrigger questCompletionTrigger;
    [SerializeField] private Transform bossSpawnPosition;
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private string bossName;

    [SerializeField] List<GameObject> areaBlockers = new();
    [SerializeField, Tooltip("Записи фаз босса со специальными действиями, использующими объекты этой арены.")]
    private EnemyPhaseConfiguration phaseConfiguration = new EnemyPhaseConfiguration();
    [HideInInspector] public EnemyServiceLocator bossServices;
    public BossArenaState state;
    public EnemyPhaseConfiguration PhaseConfiguration => phaseConfiguration;

    public static Action<string, float> AreaEntered;
    public static Action<float> BossHealthUpdated;
    /// <summary>Битва завершена победой, смертью игрока или выходом с арены.</summary>
    public static Action BossFinished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActiveBattles()
    {
        activeBattleCount = 0;
    }

    private void OnEnable()
    {
        GameStateManager.GameStateChanged += OnGameStateChanged;
    }

    public void Init()
    {
        activator = GetComponentInChildren<BossArenaActivator>();
        questCompletionTrigger = GetComponent<QuestCompletionTrigger>();
        state.arenaId = GetComponent<UniqueId>().uniqueId;
        if (activator != null) activator.ArenaEntered += OnArenaEntered;

        ToggleBlockers(false);
    }


    private void OnDisable()
    {
        if (activator != null) activator.ArenaEntered -= OnArenaEntered;
        GameStateManager.GameStateChanged -= OnGameStateChanged;
        EndBattle();
    }

    public void LoadData(BossArenaState loadState)
    {
        state.bossKilled = loadState.bossKilled;
        state.wasActivated = loadState.wasActivated;
    }

    private void ToggleBlockers(bool enabled)
    {
        if (areaBlockers.Count == 0)
        {
            Debug.Log("no blockers assigned");
            return;
        }
        foreach (var b in areaBlockers)
        {
            if (b == null) continue;
            b.GetComponent<MeshRenderer>().enabled = enabled;
            b.GetComponent<Collider>().isTrigger = !enabled;
        }
    }

    private void OnArenaEntered()
    {
        if (state.wasActivated || state.bossKilled) return;
        GameObject go = Instantiate(bossPrefab, bossSpawnPosition.position, Quaternion.LookRotation(bossSpawnPosition.forward));
        bossServices = go.GetComponent<EnemyServiceLocator>();
        if (phaseConfiguration.phases.Count > 0) bossServices.ConfigurePhases(phaseConfiguration);
        bossServices.Init();
        player = FindAnyObjectByType<PlayerManager>();
        bossServices.fovController.SetLockedTarget(player.GetComponentInChildren<IDamagable>());
        bossServices.statsManager.Health.CurrentChanged += OnBossHealthChanged;
        bossServices.statsManager.Health.Depleted += OnBossDeath;
        player.serviceLocator.lifecycle.PlayerDied += EndBattle;
        state.wasActivated = true;
        battleActive = true;
        activeBattleCount++;
        AreaEntered?.Invoke(bossName, bossServices.statsManager.Health.Current);

        ToggleBlockers(true);


    }

    private void OnBossDeath()
    {
        state.bossKilled = true;
        EndBattle();
        if (questCompletionTrigger != null) questCompletionTrigger.Trigger();
        else Debug.Log("Триггер завершения квеста не назначен.");
    }

    private void OnGameStateChanged(GameState gameState)
    {
        if (gameState == GameState.Transition || gameState == GameState.Menu)
            EndBattle();
    }

    private void EndBattle()
    {
        if (!battleActive) return;
        battleActive = false;
        activeBattleCount--;

        if (player != null) player.serviceLocator.lifecycle.PlayerDied -= EndBattle;
        if (bossServices != null)
        {
            bossServices.statsManager.Health.CurrentChanged -= OnBossHealthChanged;
            bossServices.statsManager.Health.Depleted -= OnBossDeath;
        }

        ToggleBlockers(false);
        BossFinished?.Invoke();
    }

    private void OnBossHealthChanged(float current) => BossHealthUpdated?.Invoke(current);
    private void OnDrawGizmos()
    {
        if (bossSpawnPosition == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(bossSpawnPosition.position, .5f);
    }
}
