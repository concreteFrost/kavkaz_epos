using System;
using System.Collections.Generic;
using UnityEngine;

// Изолированные зависимости, не относящиеся к сопровождению. Навигация и проверяемые компоненты взяты из проекта.
namespace NUnit.Framework { }
public interface IDamagable { bool IsDead { get; } bool IsDamaged { get; } bool IsKnockedOut { get; } }
public interface ICharacterLifeCycle { }
public interface IInteractor
{
    ICharacterLifeCycle LifeCycleController { get; }
    CharacterStatsController StatsController { get; }
    CharacterStatsModifier StatsModifier { get; }
}
public interface IPlayerInteractor : IInteractor { PlayerMotor Motor { get; } }
public class PlayerMotor : MonoBehaviour { }
public class PlayerLifecycle : MonoBehaviour, ICharacterLifeCycle { public Action PlayerDied, Respawned; }
public class PlayerServiceLocator : MonoBehaviour { public PlayerLifecycle lifecycle; }
public class PlayerManager : MonoBehaviour { public PlayerServiceLocator serviceLocator; }
public class GameRunner : MonoBehaviour
{
    public static GameRunner Instance;
    public static Action<PlayerManager> Bootstraped;
    public PlayerManager Player;
}
public class UniqueId : MonoBehaviour { public string uniqueId; }
public class AnimalAnimatorController : MonoBehaviour, ISpecialActionAnimator
{
    public void Init(Animator animator, AnimalMotor motor) { }
    public bool IsSpecialActionInProgress { get; set; }
    public bool TryPlaySpecialAction() => false;
}
public class CharacterAudioManager : MonoBehaviour, ICharacterAudio
{
    public void PlayAlert() { }
    public void PlayAttack() { }
    public void PlayPowerAttack() { }
    public void PlaySpecialAction() { }
}
public class CharacterStatsController
{
    public HealthModel Health = new HealthModel();
    public CharacterStatsData SaveStatsData() => new CharacterStatsData();
    public void LoadStatsData(CharacterStatsData state) { }
    public void Init() { }
    public SpeedModel Speed = new SpeedModel();
    public StatsSO statsSO = new StatsSO();
    public void ResetAllStats() { }
}
public class StatsSO { public string characterName = "NPC"; }
public class SpeedModel { public float WalkSpeed = 2f, RunSpeed = 4f, StrafeSpeed = 1f; }
public class CharacterStatsModifier
{
    public List<SavedEffectData> SaveEffectData() => new List<SavedEffectData>();
    public void LoadEffectsData(List<SavedEffectData> effects) { }
    public void ClearNegativeStatEffects() { }
    public void Init(CharacterStatsController stats, CharacterEffectVisualizer visualizer, AnimalDamageController damage) { }
}
public class CharacterFootstepProvider : MonoBehaviour { }
public class CharacterEffectVisualizer : MonoBehaviour { }
public class AnimalBoneSocket : MonoBehaviour { public void Init() { } }
public class EnemyFOVController : MonoBehaviour { }
public class CharacterLootDistributer : MonoBehaviour { }
public class AiHealthUI : MonoBehaviour { public void Init(CharacterStatsController stats) { } }
public class AnimalAnimatorLookAt : MonoBehaviour { public void Init(Animator animator, AnimalMotor motor, IDamagable damage) { } }
public class AnimalDamageController : MonoBehaviour, IDamagable
{
    public bool IsDead => false;
    public bool IsDamaged => false;
    public bool IsKnockedOut => false;
    public void Init(Transform self, CharacterStatsController stats, CharacterStatsModifier modifier, AnimalAnimatorController animator, CharacterAudioManager audio, AiHealthUI ui) { }
}
public class AnimalLifecycle : MonoBehaviour
{
    public Vector3 respawnPosition;
    public void Respawn(Vector3 position) { }
    public void PerformDeath() { }
    public void SetStartingPosition(Vector3 position) { }
    public void Init(AnimalDamageController damage, CharacterStatsController stats, CharacterStatsModifier modifier,
        CharacterAudioManager audio, CharacterLootDistributer loot, IBrain brain, AnimalMotor motor,
        AgentController navigation, AnimalAnimatorController animator, Transform self, EnemyFOVController fov) { }
}
[Serializable] public class CharacterStatsData { }
[Serializable] public class SavedEffectData { }
public class BaseHumanoidAnimatorController
{
    public void ResetAnimator() { }
    public void PlayThankYou() { }
    public void PlayTalk() { }
}
public enum GameState { Game, Dialogue }
public static class GameStateManager { public static Action<GameState> GameStateChanged; }
public static class PlayerGameInput { public static Action ProceedDialogue, QuitDialogue; }
public class WithIdSO : ScriptableObject { public string id; }
public static class ScriptablePaths { public const string BASE_PATH = "Tests", DIALOGUE_LINE__PATH = "Tests"; }
[Serializable] public class ItemData
{
    public ScriptableObject itemSO;
    public int quantity = 1;
    public ItemData CreateInstance() => new ItemData { itemSO = itemSO, quantity = quantity };
}
public class SaveGameData { public List<QuestState> questsStates; }
public class LevelState { public List<BonfireState> bonfireStates; public CharactersState characterStates; }
public class HealthModel { public float Current = 100f; }
public class EnemyServiceLocator : MonoBehaviour
{
    public string uid;
    public CharacterStatsController statsManager = new CharacterStatsController();
    public CharacterStatsModifier statsModifier = new CharacterStatsModifier();
    public AnimalLifecycle lifecycle;
    public void Init() { }
}
public class AnimalEnemyServiceLocator : EnemyServiceLocator { }
public class FriendlyNpcServiceLocator : MonoBehaviour
{
    public string uid;
    public AnimalLifecycle lifecycle;
    public TestNpcDialogue dialogueController = new TestNpcDialogue();
    public void Init() { }
}
public class TestNpcDialogue { public bool wasIntroduced; public void LoadData(bool value) { } }
[Serializable] public class BonfireState { public bool isDiscovered; public string bonfireId; }
public class BiomInfoSO : ScriptableObject { public string biomName; }
public class Bonfire : MonoBehaviour
{
    public static Action<string> BonfireMessage;
    public bool isDiscovered;
    public string id;
    public virtual string ActionText() => "";
    public virtual string InteractionName() => "";
    public virtual void Interact(IInteractor picker) { }
    public Vector3 GetRespawnPosition() => transform.position;
    public void Init() { }
    public void DiscoverBonfire() { }
    public void LoadData(BonfireState state) { }
}
public class SceneTransitionManager
{
    public static SceneTransitionManager Instance = new SceneTransitionManager();
    public static bool CanLoadScene(string name) => true;
    public int TravelCalls;
    public void TravelToLevel(string scene, Vector3 pos) { TravelCalls++; }
}
