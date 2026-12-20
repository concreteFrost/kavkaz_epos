using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class CharactersManager : MonoBehaviour
{
    public List<EnemyServiceLocator> enemies = new List<EnemyServiceLocator>();
    public List<AnimalEnemyServiceLocator> agressiveAnimals = new List<AnimalEnemyServiceLocator>();
    public List<FriendlyNpcServiceLocator> friendlyNpcs = new List<FriendlyNpcServiceLocator>();
    public static Action CharacterStatesUpdated;
    private List<AnimalFriendlyServiceLocator> friendlyAnimals = new List<AnimalFriendlyServiceLocator>();

    public void Init()
    {

        FindAllCharacters();
    }

    private void FindAllCharacters()
    {
        enemies = GetComponentsInChildren<EnemyServiceLocator>().ToList();
        foreach (EnemyServiceLocator locator in enemies)
        {
            locator.Init();
        }
        agressiveAnimals = GetComponentsInChildren<AnimalEnemyServiceLocator>().ToList();

        foreach (AnimalEnemyServiceLocator locator in agressiveAnimals)
        {
            locator.Init();
        }

        friendlyAnimals = GetComponentsInChildren<AnimalFriendlyServiceLocator>().ToList();
        foreach (var animal in friendlyAnimals)
            animal.Init();

        friendlyNpcs = GetComponentsInChildren<FriendlyNpcServiceLocator>().ToList();
        foreach (FriendlyNpcServiceLocator locator in friendlyNpcs)
        {
            locator.Init();
        }

        CharacterStatesUpdated?.Invoke();
    }

    public CharactersState SaveCharacters()
    {
        CharactersState state = new CharactersState();
        state.enemyStates = SaveEnemies();
        state.animalStates = SaveAnimals();
        state.friendlyAnimalStates = SaveFriendlyAnimals();
        state.friendlyNpcStates = SaveQuestProviderNpcState();

        return state;
    }

    private List<EnemyState> SaveEnemies()
    {
        List<EnemyState> states = new List<EnemyState>();
        foreach (var enemy in enemies)
        {
            EnemyState state = new EnemyState();

            Vector3 position = enemy.transform.position;

            state.enemyId = enemy.uid;

            state.enemyPosition[0] = position.x;
            state.enemyPosition[1] = position.y;
            state.enemyPosition[2] = position.z;

            state.statsData = enemy.statsManager.SaveStatsData();
            state.effectData = enemy.statsModifier.SaveEffectData();

            states.Add(state);
        }

        return states;
    }



    private List<EnemyState> SaveAnimals()
    {
        List<EnemyState> states = new List<EnemyState>();
        foreach (var animal in agressiveAnimals)
        {
            EnemyState state = new EnemyState();
            Vector3 position = animal.transform.position;

            state.enemyId = animal.uid;
            state.enemyPosition[0] = position.x;
            state.enemyPosition[1] = position.y;
            state.enemyPosition[2] = position.z;
            state.statsData = animal.statsManager.SaveStatsData();
            state.effectData = animal.statsModifier.SaveEffectData();
            states.Add(state);
        }
        return states;
    }

    private List<FriendlyAnimalState> SaveFriendlyAnimals()
    {
        var states = new List<FriendlyAnimalState>();
        foreach (var animal in friendlyAnimals)
        {
            if (string.IsNullOrEmpty(animal.uid))
            {
                Debug.LogWarning("Позиция мирного животного не сохранена: назначьте ему UniqueId.", animal);
                continue;
            }
            Vector3 position = animal.PositionForSave;
            states.Add(new FriendlyAnimalState
            {
                animalId = animal.uid,
                position = new[] { position.x, position.y, position.z }
            });
        }
        return states;
    }

    private void LoadFriendlyAnimals(List<FriendlyAnimalState> states)
    {
        if (states == null) return;
        foreach (var state in states)
        {
            if (state == null || state.position == null || state.position.Length != 3) continue;
            var animal = friendlyAnimals.Find(x => x.uid == state.animalId);
            if (animal != null)
                animal.LoadPosition(new Vector3(state.position[0], state.position[1], state.position[2]));
        }
    }

    private List<FriendlyNpcState> SaveQuestProviderNpcState()
    {
        List<FriendlyNpcState> states = new List<FriendlyNpcState>();

        foreach (var npc in friendlyNpcs)
        {
            FriendlyNpcState state = new FriendlyNpcState();

            state.npcId = npc.uid;
            state.wasIntroduced = npc.dialogueController.wasIntroduced;

            Vector3 position = npc.transform.position;

            state.npcPosition[0] = position.x;
            state.npcPosition[1] = position.y;
            state.npcPosition[2] = position.z;


            states.Add(state);

        }

        return states;
    }



    public void LoadCharactersData(LevelState levelState)
    {


        var enemieDatas = levelState.characterStates.enemyStates;

        foreach (var enemy in enemieDatas)
        {
            var match = enemies.Find((x) => x.uid == enemy.enemyId);

            if (match != null)
            {
                match.lifecycle.Respawn(Vector3.zero);

                match.transform.position = new Vector3(enemy.enemyPosition[0], enemy.enemyPosition[1], enemy.enemyPosition[2]);

                match.statsManager.LoadStatsData(enemy.statsData);

                if (match.statsManager.Health.Current <= 0)
                {
                    match.lifecycle.PerformDeath();
                }

            }
        }

        LoadAnimals(levelState.characterStates.animalStates);
        LoadFriendlyAnimals(levelState.characterStates.friendlyAnimalStates);

        var friendlyNpcDatas = levelState.characterStates.friendlyNpcStates;

        foreach (var friendNpc in friendlyNpcDatas)
        {
            var match = friendlyNpcs.Find((x) => x.uid == friendNpc.npcId);

            if (match != null)
            {
                match.lifecycle?.Respawn(Vector3.zero); //респавн позиция здесь не важна
                match.transform.position = new Vector3(friendNpc.npcPosition[0], friendNpc.npcPosition[1], friendNpc.npcPosition[2]);
                match.dialogueController.LoadData(friendNpc.wasIntroduced);

            }
        }

        CharacterStatesUpdated?.Invoke();
    }


    private void LoadAnimals(List<EnemyState> animalDatas)
    {
        if (animalDatas == null) return;

        foreach (var animal in animalDatas)
        {
            var match = agressiveAnimals.Find((x) => x.uid == animal.enemyId);
            if (match == null) continue;

            Vector3 respawnPosition = match.lifecycle.respawnPosition;
            match.lifecycle.Respawn(new Vector3(animal.enemyPosition[0], animal.enemyPosition[1], animal.enemyPosition[2]));
            match.lifecycle.SetStartingPosition(respawnPosition);
            match.statsManager.LoadStatsData(animal.statsData);

            if (match.statsManager.Health.Current <= 0)
                match.lifecycle.PerformDeath();
            else if (animal.effectData != null)
                match.statsModifier.LoadEffectsData(animal.effectData);
        }
    }

    public void RespawnAllCharacters()
    {
        foreach (var animal in agressiveAnimals)
        {
            animal.lifecycle.Respawn(animal.lifecycle.respawnPosition);
        }

        foreach (var character in enemies)
        {
            character.lifecycle.Respawn(Vector3.zero); //респавн позиция здесь не важна
        }
    }

}
