using FMOD.Studio;
using FMODUnity;
using System;
using UnityEngine;

[Serializable]
public class SaveLevelData
{
    public string levelId;
    public LevelState levelState;
}

public class LevelManager : MonoBehaviour
{
    [SerializeField] BiomInfoSO biomInfoSO;
    [SerializeField]

    [HideInInspector] public LevelState levelState;

    [SerializeField] private LootManager lootManager;
    [SerializeField] private CharactersManager charactersManager;
    [SerializeField] private BonfireManager bonfireManager;
    [SerializeField] private BossesManager bossesManager;
    [SerializeField] private HubManager hubManager;
    [SerializeField] private TrapsManager trapsManager;

    [SerializeField] private DoorsManager doorsManager;
    [SerializeField] private MerchantsManager merchantsManager;
    [SerializeField] private SpawnPositionManager spawnPositionManager;

    public static Action<string> LevelInfoUpdated;
    public static Action<string> LevelLoaded;

    public string GetLevelName() => levelState.levelId;

    public EventReference BiomMusic() => biomInfoSO.biomMusicEvent;

    #region Init

    public void Init()
    {
        InitSystems();
    }

    private void OnDisable()
    {
        Bonfire.BonfireInteracted -= ReloadLevelOnRest;
    }

    //private void Start()
    //{
    //    LevelInfoUpdated?.Invoke(biomInfoSO.biomName);
    //    LevelLoaded?.Invoke(biomInfoSO.biomName);
    //}

    public void InitSystems()
    {
        
        levelState = new LevelState();

        levelState.levelId = biomInfoSO.biomName;

        charactersManager?.Init();
        lootManager?.Init();
       
        bonfireManager?.Init(GetLevelName());
        bossesManager?.Init();
        hubManager?.Init();  
        trapsManager?.Init();
        doorsManager?.Init();
        if (merchantsManager != null) merchantsManager.Init();
        spawnPositionManager?.Init();

        Bonfire.BonfireInteracted += ReloadLevelOnRest;
    }

    #endregion

    #region Level State Control

    public void ReloadWholeLevelState()
    {
        ProjectilePoolManager.Instance?.ClearPools();
        
        charactersManager?.RespawnAllCharacters();
        lootManager?.ClearDynamicLoot();
        trapsManager?.ResetTraps();
    }

    public void ReloadLevelOnRest(string val)
    {
        ProjectilePoolManager.Instance?.ClearPools();
        trapsManager?.ResetTraps();
        charactersManager?.RespawnAllCharacters();
    }

    /// <summary>Возвращает координаты точки появления по ключу; без ключа — точки по умолчанию.</summary>
    public Vector3 GetSpawnPosition(SpawnPositionSO key = null)
    {
        SpawnPosition spawnPosition = spawnPositionManager != null ? spawnPositionManager.GetSpawnPosition(key) : null;
        if (spawnPosition != null) return spawnPosition.Position;

        Debug.LogError($"На уровне «{gameObject.scene.name}» не настроены точки появления.", this);
        return transform.position;
    }

    #endregion



    #region Save/Load

    public LevelState SaveLevelState()
    {
        if (lootManager != null)
        {
            levelState.staticLootStates = lootManager.SaveLootData();
            levelState.dynamicLootStated = lootManager.SaveDynamicLoot();
        }

        if (charactersManager != null)
        {
            levelState.characterStates = charactersManager.SaveCharacters();
        }

        if (bonfireManager != null)
        {
            levelState.bonfireStates = bonfireManager.SaveBonfireStates();
        }

        if (bossesManager != null)
        {
            levelState.bossArenaStates = bossesManager.SaveBossesState();
        }

        if(trapsManager != null)
        {
            levelState.trapStates = trapsManager.SaveTrapState();
        }

        if(doorsManager != null)
        {
            levelState.doorsState = doorsManager.SaveDoorsState();
        }

        if (merchantsManager != null)
        {
            levelState.merchantStates = merchantsManager.SaveMerchantsState();
        }

        return levelState;
    }

    public void LoadLevelState(LevelState state)
    {
        if (state == null)
        {
            Debug.LogWarning("LevelState is null");
            return;
        }

        ProjectilePoolManager.Instance?.ClearPools();
        levelState = state;

        charactersManager?.LoadCharactersData(state);

        lootManager?.LoadLootData(state);
        lootManager?.LoadDynamicLoot(state);

       
        bonfireManager?.LoadBonfireDatas(state);
        bossesManager?.LoadBossesState(state);
        trapsManager?.LoadTrapsData(state);
        doorsManager?.LoadDoorsState(state);
        if (merchantsManager != null) merchantsManager.LoadMerchantsState(state);
      
        LevelInfoUpdated?.Invoke(biomInfoSO.biomName);

    }

    #endregion


}
