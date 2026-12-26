using System;
using UnityEngine;
using System.Collections.Generic;
using System.Runtime.Serialization;

[Serializable]
public class LevelState
{
    public string levelId;
    
    public List<LootState> staticLootStates = new List<LootState>(); 
    public List<DynamicLootState> dynamicLootStated = new List<DynamicLootState>();

    public List<TrapState> trapStates  = new List<TrapState>();

    public List<DoorState> doorsState = new List<DoorState>();
  
    public List<BonfireState> bonfireStates = new List<BonfireState>();
    public List<BossArenaState> bossArenaStates = new List<BossArenaState>();

    // В сохранениях, созданных до появления торговцев, этого поля нет.
    [OptionalField] public List<MerchantState> merchantStates = new List<MerchantState>();

    public CharactersState characterStates;
    //public List<CombatItemData> combatItemDatas = new List<CombatItemData>();
    //public List<BaseHumanoidAiServiceLocator> chracters = new List<BaseHumanoidAiServiceLocator>(); 


}
