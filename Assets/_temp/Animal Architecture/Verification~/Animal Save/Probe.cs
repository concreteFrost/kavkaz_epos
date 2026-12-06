using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;
namespace UnityEngine {
 public class MonoBehaviour { public Transform transform=new Transform(); public bool isActiveAndEnabled=true; public T[] GetComponentsInChildren<T>()=>Array.Empty<T>(); }
 public class Transform { public Vector3 position; public Transform transform=>this; }
 public struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;} public static Vector3 zero=>new Vector3(); }
 public class Collider { public bool enabled=true; }
}
public interface ICharacterLifeCycle {}
public interface IBrain {void ForceStop();void SetInitialState();}
[Serializable] public class CharacterStatsData {public float currentHealth;}
[Serializable] public class SavedEffectData {public string effectId; public float duration;}
public class Health { public float Current=100; public event Action Depleted; }
public class CharacterStatsController { public Health Health=new Health(); public CharacterStatsData SaveStatsData()=>new CharacterStatsData{currentHealth=Health.Current}; public void LoadStatsData(CharacterStatsData s){Health.Current=s.currentHealth;} public void ResetAllStats(){Health.Current=100;} }
public class CharacterStatsModifier {public List<SavedEffectData> effects=new List<SavedEffectData>(); public List<SavedEffectData> SaveEffectData()=>new List<SavedEffectData>(effects); public void ClearAllStats()=>effects.Clear(); public void LoadEffectsData(List<SavedEffectData> e){effects=new List<SavedEffectData>(e);} }
public class BaseDamageController {public bool IsDead; public bool IsKnockedOut; public Collider body=new Collider(); public Transform origin=new Transform(); public Collider DamageCollider()=>body;public Transform GetOrigin()=>origin;}
public class AnimalDamageController:BaseDamageController { public void ResetDamageReaction(){} }
public class CharacterAudioManager {public void PlayDeath(){} }
public class AnimalMotor {public bool StopMove,BlockRotation; public void StopMovement(){} public void ResetLockTarget(){} public void ResetSprint(){} }
public class AgentController {public bool enabled=true;public void DisableAgent(){enabled=false;}public void EnableAgent(){enabled=true;} }
public class Animation {public void Rebind(){} }
public class AnimalAnimatorController {public bool isSpecialActionInProgress; public Animation Animator()=>new Animation();public void PlayDeath(){} }
public class EnemyFOVController { public void ResetLockedTarget(){} }
public class CharacterLootDistributer {public int drops;public void HandleLootGenerate(Vector3 pos){drops++;} }
public class Brain:IBrain {public void ForceStop(){}public void SetInitialState(){} }
public class HumanoidAiLifecycle { public void Respawn(Vector3 p){} public void PerformDeath(){} }
public class EnemyServiceLocator:MonoBehaviour {public string uid;public CharacterStatsController statsManager=new CharacterStatsController();public CharacterStatsModifier statsModifier=new CharacterStatsModifier();public HumanoidAiLifecycle lifecycle=new HumanoidAiLifecycle();public void Init(){} }
public class AnimalEnemyServiceLocator:MonoBehaviour {public string uid;public CharacterStatsController statsManager=new CharacterStatsController();public CharacterStatsModifier statsModifier=new CharacterStatsModifier();public AnimalLifecycle lifecycle=new AnimalLifecycle();public AnimalDamageController damage=new AnimalDamageController();public CharacterLootDistributer loot=new CharacterLootDistributer();public AgentController agent=new AgentController();public void Init(){lifecycle.Init(damage,statsManager,statsModifier,new CharacterAudioManager(),loot,new Brain(),new AnimalMotor(),agent,new AnimalAnimatorController(),transform);} }
public class Dialogue {public bool wasIntroduced;public void LoadData(bool b){} }
public class FriendlyNpcServiceLocator:MonoBehaviour {public string uid;public HumanoidAiLifecycle lifecycle=new HumanoidAiLifecycle();public Dialogue dialogueController=new Dialogue();public void Init(){} }
public class LevelState {public CharactersState characterStates;}
class Probe {
 static int checks;static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
 static bool Position(Vector3 a,float x,float y,float z)=>a.x==x&&a.y==y&&a.z==z;
 static AnimalEnemyServiceLocator Animal(string id,float x){var a=new AnimalEnemyServiceLocator{uid=id};a.transform.position=new Vector3(x,0,0);a.Init();return a;}
 static void Main(string[] args){
  AppContext.SetSwitch("System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization",true);
  var formatter=new BinaryFormatter();
  if(args.Length>0){using(var f=File.OpenRead(args[0])) {var legacy=(CharactersState)formatter.Deserialize(f);Check(legacy.enemyStates.Count==1,"legacy enemy retained");Check(legacy.animalStates==null,"legacy absent optional field");var oldManager=new CharactersManager();oldManager.LoadCharactersData(new LevelState{characterStates=legacy});Check(true,"legacy missing list loads");}}
  var manager=new CharactersManager();var wolf=Animal("wolf-stable-id",10);var other=Animal("other-stable-id",50);manager.agressiveAnimals.Add(wolf);manager.agressiveAnimals.Add(other);
  wolf.transform.position=new Vector3(2,3,4);wolf.statsManager.Health.Current=37;wolf.statsModifier.effects.Add(new SavedEffectData{effectId="poison",duration=6});
  var saved=manager.SaveCharacters();Check(saved.animalStates.Count==2,"animal list saved");Check(saved.animalStates[0].enemyId==wolf.uid,"persistent id saved");Check(saved.animalStates[0].effectData[0].duration==6,"effect time saved");
  using(var stream=new MemoryStream()){formatter.Serialize(stream,saved);stream.Position=0;saved=(CharactersState)formatter.Deserialize(stream);}
  Check(saved.animalStates[0].statsData.currentHealth==37,"binary roundtrip stats");
  wolf.transform.position=Vector3.zero;wolf.statsManager.Health.Current=1;wolf.statsModifier.ClearAllStats();manager.agressiveAnimals.Reverse();manager.LoadCharactersData(new LevelState{characterStates=saved});
  Check(Position(wolf.transform.position,2,3,4),"position restored by id despite reorder");Check(wolf.statsManager.Health.Current==37,"health restored");Check(wolf.statsModifier.effects.Count==1 && wolf.statsModifier.effects[0].effectId=="poison","effects restored");Check(Position(wolf.lifecycle.respawnPosition,10,0,0),"original home retained");Check(wolf.loot.drops==0,"alive load no loot");
  saved.animalStates[0].statsData.currentHealth=0;manager.LoadCharactersData(new LevelState{characterStates=saved});Check(wolf.damage.IsDead,"dead state restored");Check(!wolf.agent.enabled&&!wolf.damage.body.enabled,"dead nav and collider disabled");Check(wolf.loot.drops==0,"dead load no duplicate loot");
  manager.LoadCharactersData(new LevelState{characterStates=saved});Check(wolf.loot.drops==0,"repeat load no loot");
  manager.RespawnAllCharacters();Check(!wolf.damage.IsDead&&wolf.agent.enabled&&wolf.damage.body.enabled,"rest respawns animal");Check(Position(wolf.transform.position,10,0,0),"rest returns original home");Check(wolf.statsManager.Health.Current==100,"rest restores health");
  wolf.lifecycle.Die();wolf.lifecycle.Die();Check(wolf.loot.drops==1,"ordinary death drops once");
  manager.agressiveAnimals.Remove(other);manager.LoadCharactersData(new LevelState{characterStates=saved});Check(true,"removed animal skipped");
  Console.WriteLine($"PASS: {checks} save/load assertions (Unity services are test doubles; no Play Mode)");
 }
}
