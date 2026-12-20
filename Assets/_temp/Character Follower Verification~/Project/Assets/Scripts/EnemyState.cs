using System.Collections.Generic;
using System;

[Serializable]
public class EnemyState
{
    public string enemyId;
    public float[] enemyPosition = new float[3];    

    public CharacterStatsData statsData;
    public List<SavedEffectData> effectData;

}

[Serializable]
public class FriendlyNpcState {
    public string npcId;
    public float[] npcPosition = new float[3];
    public bool wasIntroduced;
    //public QuestDialogueState npcQuestsState;

}

[Serializable]
public class CharactersState
{
    public List<EnemyState> enemyStates = new List<EnemyState>();   
    [System.Runtime.Serialization.OptionalField]
    public List<EnemyState> animalStates = new List<EnemyState>();
    [System.Runtime.Serialization.OptionalField]
    public List<FriendlyAnimalState> friendlyAnimalStates = new List<FriendlyAnimalState>();
    public List<FriendlyNpcState> friendlyNpcStates = new List<FriendlyNpcState>(); 
}

[Serializable]
public class FriendlyAnimalState
{
    public string animalId;
    public float[] position = new float[3];
}
