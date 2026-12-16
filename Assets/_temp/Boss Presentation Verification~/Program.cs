using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

static class Program
{
    static int passed;
    static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
    static void Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, args);
    static void Check(bool value, string name) { if (!value) throw new Exception(name); passed++; Console.WriteLine("PASS " + name); }

    static void Main()
    {
        var wrapper = new GameObject();
        var slider = new UnityEngine.UI.Slider();
        var ui = new BossArenaUI();
        Set(ui, "wrapper", wrapper);
        Set(ui, "slider_BossHealth", slider);
        Set(ui, "text_bossName", new TMPro.TextMeshProUGUI());
        ui.SetGameState(GameState.Game);
        Check(!wrapper.activeSelf, "No panel outside a battle");
        ui.ShowPanel("Boss", 100);
        Check(wrapper.activeSelf && slider.value == 100, "Battle starts with full health");
        ui.UpdateHealthSlider(37);
        ui.SetGameState(GameState.ContextMenu);
        Check(wrapper.activeSelf && slider.value == 37, "In-game menu preserves visibility and health");
        ui.SetGameState(GameState.Dialogue);
        Check(!wrapper.activeSelf, "Dialogue hides the panel");
        ui.UpdateHealthSlider(22);
        ui.SetGameState(GameState.Game);
        Check(wrapper.activeSelf && slider.value == 22, "Returning from dialogue preserves current health");
        ui.SetGameState(GameState.Transition);
        Check(!wrapper.activeSelf, "Transition hides the panel");
        ui.SetGameState(GameState.Menu);
        Check(!wrapper.activeSelf, "Main menu hides the panel");
        ui.HidePanel();
        ui.SetGameState(GameState.Game);
        Check(!wrapper.activeSelf, "Ended battle cannot reappear when closing a menu");

        var audio = new GlobalAudioManager();
        Call(audio, "OnEnable");
        var music = new FMODUnity.EventReference { Guid = Guid.NewGuid() };
        audio.PlayMusic(music);
        BossArenaController.AreaEntered?.Invoke("Boss", 100);
        Check(AudioEventPlayer.Last.parameter == 1, "Battle selects boss music");
        audio.PlayMusic(music);
        Check(AudioEventPlayer.Last.parameter == 0 && AudioEventPlayer.Starts == 1, "Same music resets parameter without restarting event");
        BossArenaController.AreaEntered?.Invoke("Boss", 100);
        BossArenaController.BossFinished?.Invoke();
        Check(AudioEventPlayer.Last.parameter == 0, "Battle end restores biome music");

        int finished = 0;
        BossArenaController.BossFinished += () => { finished++; ui.HidePanel(); };
        foreach (string reason in new[] { "PlayerDeath", "BossDeath", "Transition", "Disable" })
        {
            var arena = new BossArenaController { state = new BossArenaState(), bossServices = new EnemyServiceLocator() };
            var player = new PlayerManager();
            var blocker = new GameObject();
            Set(arena, "player", player);
            Set(arena, "battleActive", true);
            Set(arena, "areaBlockers", new List<GameObject> { blocker });
            // Подписки устанавливаются так же, как при входе на арену.
            var end = (Action)Delegate.CreateDelegate(typeof(Action), arena, "EndBattle");
            player.serviceLocator.lifecycle.PlayerDied += end;
            Call(arena, "OnEnable");
            ui.SetGameState(GameState.Game);
            ui.ShowPanel("Boss", 100);
            BossArenaController.AreaEntered?.Invoke("Boss", 100);
            int before = finished;
            if (reason == "PlayerDeath") player.serviceLocator.lifecycle.PlayerDied?.Invoke();
            if (reason == "BossDeath") Call(arena, "OnBossDeath");
            if (reason == "Transition") GameStateManager.GameStateChanged?.Invoke(GameState.Transition);
            if (reason == "Disable") Call(arena, "OnDisable");
            Check(finished == before + 1 && !wrapper.activeSelf && AudioEventPlayer.Last.parameter == 0, reason + " ends UI and music together");
            Check(arena.state.bossKilled == (reason == "BossDeath"), reason + " preserves victory status");
            Check(player.serviceLocator.lifecycle.PlayerDied == null, reason + " unsubscribes player death");
            Check(blocker.GetComponent<Collider>().isTrigger, reason + " releases blockers");
            Call(arena, "OnDisable");
            Check(finished == before + 1, reason + " cleanup is idempotent");
        }
        Call(audio, "OnDisable");
        AudioEventPlayer.Last.parameter = 42;
        BossArenaController.AreaEntered?.Invoke("Boss", 100);
        Check(AudioEventPlayer.Last.parameter == 42, "Disabled audio unsubscribes battle events");
        Console.WriteLine($"Passed {passed} checks.");
    }
}

namespace UnityEngine
{
    public class Object { }
    public class MonoBehaviour : Object
    {
        public GameObject gameObject = new GameObject();
        public Transform transform = new Transform();
        protected T GetComponent<T>() where T : new() => new T();
        protected T GetComponentInChildren<T>() where T : new() => new T();
        protected static T FindAnyObjectByType<T>() where T : new() => new T();
        protected static GameObject Instantiate(GameObject prefab, Vector3 position, Quaternion rotation) => prefab;
        protected static void Destroy(object value) { }
    }
    public class GameObject
    {
        public bool activeSelf;
        readonly Dictionary<Type, object> components = new Dictionary<Type, object>();
        public void SetActive(bool value) => activeSelf = value;
        public T GetComponent<T>() where T : new() { if (!components.TryGetValue(typeof(T), out var value)) components[typeof(T)] = value = new T(); return (T)value; }
    }
    public class Transform { public Vector3 position, forward; }
    public struct Vector3 { }
    public struct Quaternion { public static Quaternion LookRotation(Vector3 forward) => default; }
    public class MeshRenderer { public bool enabled; }
    public class Collider { public bool isTrigger; }
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class Tooltip : Attribute { public Tooltip(string text) { } }
    public static class Debug { public static void Log(string text) { } }
    public struct Color { public static Color red; }
    public static class Gizmos { public static Color color; public static void DrawSphere(Vector3 pos, float radius) { } }
}
namespace UnityEngine.UI { public class Slider { public float maxValue, value; } }
namespace TMPro { public class TextMeshProUGUI { public string text; } }
namespace FMODUnity { public struct EventReference { public Guid Guid; public bool IsNull => Guid == Guid.Empty; } }
namespace FMOD.Studio
{
    public class FakeEvent { public float parameter; }
    public struct EventInstance
    {
        public FakeEvent value;
        public bool isValid() => value != null;
        public void setParameterByName(string name, float parameter) => value.parameter = parameter;
        public void clearHandle() => value = null;
    }
}
static class AudioEventPlayer
{
    public static FMOD.Studio.FakeEvent Last;
    public static int Starts;
    public static FMOD.Studio.EventInstance Play2D(FMODUnity.EventReference music, string parameter, float value)
    { Starts++; Last = new FMOD.Studio.FakeEvent { parameter = value }; return new FMOD.Studio.EventInstance { value = Last }; }
    public static void StopAndRelease(FMOD.Studio.EventInstance music, bool fade) { }
}
public enum GameState { Game, Transition, Menu, ContextMenu, Dialogue }
public class GameStateManager { public static Action<GameState> GameStateChanged; }
public class PlayerManager { public PlayerServiceLocator serviceLocator = new PlayerServiceLocator(); public T GetComponentInChildren<T>() => default; }
public class PlayerServiceLocator { public PlayerLifecycle lifecycle = new PlayerLifecycle(); }
public class PlayerLifecycle { public Action PlayerDied; }
public interface IDamagable { }
public class BossArenaActivator { public Action ArenaEntered; }
public class EnemyServiceLocator
{
    public FakeStats statsManager = new FakeStats();
    public FakeFov fovController = new FakeFov();
    public void Init() { }
    public void ConfigurePhases(EnemyPhaseConfiguration value) { }
}
public class FakeStats { public FakeHealth Health = new FakeHealth(); }
public class FakeHealth { public float Current = 100; public Action<float> CurrentChanged; public Action Depleted; }
public class FakeFov { public void SetLockedTarget(IDamagable target) { } }
public class EnemyPhaseConfiguration { public List<object> phases = new List<object>(); }
public class QuestCompletionTrigger { public void Trigger() { } }
public class UniqueId { public string uniqueId = "arena"; }
