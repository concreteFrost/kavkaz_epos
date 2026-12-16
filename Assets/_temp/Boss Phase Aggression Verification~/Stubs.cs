using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class MonoBehaviour
    {
        private readonly List<Coroutine> coroutines = new List<Coroutine>();
        public bool isActiveAndEnabled = true;
        public string name = "Test";
        public Transform transform = new Transform();
        public int ActiveCoroutines => coroutines.Count;
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            var coroutine = new Coroutine { Routine = routine };
            if (routine.MoveNext()) coroutines.Add(coroutine);
            return coroutine;
        }
        public void StepCoroutines()
        {
            foreach (var coroutine in coroutines.ToArray())
            {
                if (!coroutine.Routine.MoveNext()) coroutines.Remove(coroutine);
            }
        }
        public void StopAllCoroutines()
        {
            foreach (var coroutine in coroutines) (coroutine.Routine as IDisposable)?.Dispose();
            coroutines.Clear();
        }
        protected static T FindAnyObjectByType<T>() where T : class => null;
        protected static GameObject Instantiate(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            var result = new GameObject { Services = prefab.Factory() };
            GameObject.Spawned.Add(result.Services);
            return result;
        }
    }
    public class Coroutine { public IEnumerator Routine; }
    public class GameObject
    {
        public static readonly List<EnemyServiceLocator> Spawned = new List<EnemyServiceLocator>();
        public Func<EnemyServiceLocator> Factory = () => new EnemyServiceLocator();
        public EnemyServiceLocator Services;
        public T GetComponent<T>() where T : class => Services as T;
    }
    public struct Quaternion { public static Quaternion identity => default; }
    public struct Color { public static Color yellow => default; }
    public static class Gizmos { public static Color color; public static void DrawSphere(Vector3 position, float radius) { } }
    public class WaitForSeconds { public WaitForSeconds(float seconds) { } }
    public class ScriptableObject { }
    public static class Resources { public static T[] LoadAll<T>(string path) => Array.Empty<T>(); }
    public class Transform { public Vector3 position; }
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float scale) => new Vector3(a.x * scale, a.y * scale, a.z * scale);
        public Vector3 normalized
        {
            get
            {
                float length = (float)Math.Sqrt(x * x + y * y + z * z);
                return length > 0f ? new Vector3(x / length, y / length, z / length) : default;
            }
        }
        public static float Distance(Vector3 a, Vector3 b)
        {
            var delta = a - b;
            return (float)Math.Sqrt(delta.x * delta.x + delta.y * delta.y + delta.z * delta.z);
        }
    }
    public sealed class SerializeField : Attribute { }
    public sealed class HideInInspector : Attribute { }
    public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public sealed class MinAttribute : Attribute { public MinAttribute(float min) { } }
    public sealed class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    public static class Debug
    {
        public static void LogError(string message, object context) => throw new Exception(message);
        public static void Log(string message, object context) { }
    }
    public static class Time { public static float time; public static float deltaTime = 0.02f; }
    public static class Random
    {
        public static readonly Queue<int> Choices = new Queue<int>();
        public static readonly Queue<float> Values = new Queue<float>();
        public static int Calls;
        public static int ValueCalls;
        public static float value
        {
            get
            {
                ValueCalls++;
                return Values.Count > 0 ? Values.Dequeue() : 0.5f;
            }
        }
        public static Vector3 insideUnitSphere => new Vector3(0.2f, 0.1f, 0.3f);
        public static float Range(float min, float max) => min;
        public static int Range(int min, int max)
        {
            Calls++;
            int choice = Choices.Count > 0 ? Choices.Dequeue() : min;
            if (choice < min || choice >= max) throw new Exception("Random choice outside requested range");
            return choice;
        }
    }
    public static class Mathf
    {
        public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f); public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
    }
}
namespace UnityEngine.Serialization
{
    public sealed class FormerlySerializedAsAttribute : Attribute { public FormerlySerializedAsAttribute(string name) { } }
}
namespace FMODUnity { public struct EventReference { } }

public class DamageData { }
public class AnimationInfoSO { }
public static class ScriptablePaths { public const string WEAPON_ATTACK_PATH = "Test"; }
public interface IAIMovement
{
    bool IsSprinting { get; set; }
    bool StopMove { get; }
    void StopMovement();
    void ResetSprint();
    void SetLockTarget(UnityEngine.Transform target);
    void ResetLockTarget();
    void RotateToTarget(UnityEngine.Vector3 target);
    void MoveCharacter(UnityEngine.Vector3 target);
}
public interface IStrafeMovement
{
    bool CanMoveBackward { get; }
    void SetStrafe(bool active);
    void MoveLocal(UnityEngine.Vector3 direction);
    void StopStrafe();
}
public interface IDodgeMovement { bool IsDodging { get; set; } void Dodge(UnityEngine.Vector3 direction); }
public interface IJumpState { bool IsJumping { get; } }
public interface IAINavigation { bool HasCompletePath(UnityEngine.Vector3 from, UnityEngine.Vector3 to); }
public interface ICombatDefense { void SetDefense(bool active); }
public interface ICharacterAudio { void PlayPowerAttack(); void PlayAttack(); }
public interface IDamagable
{
    bool IsDead { get; set; }
    bool IsDamaged { get; }
    UnityEngine.Transform GetOrigin();
    UnityEngine.Transform GetAimTransform();
}
public interface IEnemyPerception { IDamagable currentTarget { get; } bool IsTargetVisible(); }
public interface IWeapon { AttackSO AttackSet { get; } void OverrideAttackSet(AttackSO set); }
public interface IWeaponSetter { IWeapon CurrentWeapon { get; set; } }
public interface IEmitter { bool IsEmitting { get; } void StartEmit(); void EndEmit(); }
public class EnemyStateContext { public UnityEngine.Transform self = new UnityEngine.Transform(); }
public class CharacterBehaviourStatsSO { public float aggression = 0.65f; } public class EnemyStateTracker { public readonly CharacterBehaviourStatsSO stats = new CharacterBehaviourStatsSO(); public AggressionHandler aggressionHandler; public EnemyStateTracker() { aggressionHandler = new AggressionHandler(stats); } } public class EnemyBrainContext : EnemyStateContext, IEnemyCombatContext, ISpellActionContext
{
    public FakeDamage damageController = new FakeDamage();
    public FakeMotor motor = new FakeMotor();
    public FakeStats stats = new FakeStats(); public EnemyStateTracker stateTracker = new EnemyStateTracker();
    public IWeaponSetter weaponSetter { get; set; } = new FakeWeaponSetter();
    public IEmitter emitter { get; set; } = new FakeEmitter();
    public ISpellInventory spellInventory { get; set; } = new FakeSpellInventory();
    public IEnemyPerception fov { get; set; } = new FakeFov();
    public IAINavigation agentController { get; set; } = new FakeNavigation();
    public EnemyCombatHandler CombatHandler { get; } = new EnemyCombatHandler();
    public IMeleeCombat Combat { get; set; }
    public ICombatDefense Defense { get; set; }
    public IAIMovement Motor => motor;
    public IStrafeMovement CombatMovement => null;
    public IDodgeMovement DodgeMovement => null;
    public IJumpState JumpState => motor;
    public ICharacterAudio CombatVoice => null;
    UnityEngine.Transform IEnemyCombatStateContext.self => self;
    IDamagable IEnemyCombatContext.damageController => damageController;
}
public class FakeDamage : IDamagable
{
    public bool IsDead { get; set; }
    public bool IsDamaged { get; set; }
    public UnityEngine.Transform Origin = new UnityEngine.Transform();
    public UnityEngine.Transform GetOrigin() => Origin;
    public UnityEngine.Transform GetAimTransform() => Origin;
}
public class FakeFov : IEnemyPerception
{
    public IDamagable currentTarget { get; set; } = new FakeDamage { Origin = new UnityEngine.Transform { position = new UnityEngine.Vector3(0.5f, 0f, 0f) } };
    public bool IsTargetVisible() => true;
}
public class FakeMotor : IAIMovement, IJumpState
{
    public bool IsSprinting { get; set; }
    public bool StopMove { get; set; }
    public bool IsJumping { get; set; }
    public bool IsDodging { get; set; }
    public int Stops;
    public void StopMovement() => Stops++;
    public void ResetSprint() { }
    public void SetLockTarget(UnityEngine.Transform target) { }
    public void ResetLockTarget() { }
    public void RotateToTarget(UnityEngine.Vector3 target) { }
    public void MoveCharacter(UnityEngine.Vector3 target) { }
}
public class FakeStats { public HealthModel Health = new HealthModel(100f); }
public class FakeNavigation : IAINavigation { public bool HasCompletePath(UnityEngine.Vector3 from, UnityEngine.Vector3 to) => true; }
public class FakeWeaponSetter : IWeaponSetter { public IWeapon CurrentWeapon { get; set; } }
public class FakeWeapon : IWeapon
{
    public AttackSO AttackSet { get; private set; }
    public int Overrides;
    public void OverrideAttackSet(AttackSO set) { Overrides++; AttackSet = set; }
}
public class FakeCombat : IMeleeCombat
{
    private readonly IWeaponSetter weapons;
    private Action attackEnd;
    public FakeCombat(IWeaponSetter weapons) => this.weapons = weapons;
    public bool IsAttacking { get; set; }
    public bool CanCancelAttack { get; set; }
    public AttackSO AttackSet => weapons.CurrentWeapon?.AttackSet;
    public object AttackIdentity => weapons.CurrentWeapon;
    public WeaponAttack CurrentAttack { get; private set; }
    public bool ShouldPlayAttackAudio => true;
    public float AttackBufferTime { get; set; }
    public int AttackStarts;
    public int Cancellations;
    public int Subscribers => attackEnd?.GetInvocationList().Length ?? 0;
    public event Action OnAttackEnd { add => attackEnd += value; remove => attackEnd -= value; }
    public void PerformAttack(bool loopCombo = false, Func<WeaponAttack, bool> canStartComboAttack = null)
    {
        if (IsAttacking) return;
        CurrentAttack = AttackSet.attackList[0];
        if (canStartComboAttack != null && !canStartComboAttack(CurrentAttack)) return;
        AttackStarts++;
        IsAttacking = true;
    }
    public void PerformPowerAttack() { CurrentAttack = AttackSet.powerAttack; AttackStarts++; IsAttacking = true; }
    public void EndAttack() { IsAttacking = false; attackEnd?.Invoke(); }
    public void ForceAttackCancel() { Cancellations++; ResetCombo(); }
    public void ResetCombo() { IsAttacking = false; CurrentAttack = null; }
}
public enum CombatMode { Melee, Magic }
public enum CombatTransition { Attack, Strafe, FindWeapon, Dodge }
public class EnemyCombatHandler
{
    private float cooldownUntil;
    public bool willDecideToRun;
    public bool UsePower;
    public float EmitRange = 5f;
    public bool IsAttackCooldownActive => UnityEngine.Time.time < cooldownUntil;
    public bool CanDoVoice => false;
    public void ResetCombatState(bool resetStrafeDecision = false) { }
    public void RollDefenceChance() { }
    public void UpdateDodgeChance() { }
    public bool IsStrafeBlocked() => false;
    public void UpdateBlockStrafeTimer() { }
    public bool IsChaseDistance(float distance) => distance >= 10f;
    public void UpdateDecideToRunTimer() { }
    public void StartAttackCooldown() => cooldownUntil = UnityEngine.Time.time + 1f;
    public void StartVoiceCooldown() { }
    public float GetEmitAttackDistance() => EmitRange;
    public CombatMode DecideCombatMode(float distance) => distance < 5f ? CombatMode.Melee : CombatMode.Magic;
    public bool WillUseDefence() => false;
    public bool WillPowerAttack() => UsePower;
    public void ResetDecideRunTimer() { }
    public void FinishAttackCooldown() => cooldownUntil = 0f;
    public CombatTransition GetNextDecision(bool canStrafe, bool canDodge) => CombatTransition.Attack;
    public int GetPunchesCount() => 1;
    public bool CanAttack() => !IsAttackCooldownActive;
    public void ResetDodgeChance() { }
    public void ResetPowerAttackChance() { }
}
public class ItemSO { }
public class SpellProjectileSO : ItemSO { }
public class SpellData { public ItemSO itemSO; public int quantity = 1; public float usageChance = 0.5f; }
public abstract class BaseInventory<T> : UnityEngine.MonoBehaviour where T : SpellData, new()
{
    public readonly List<T> items = new List<T>();
    protected T[] quickSlots;
    protected int currentIndex;
    public T CurrentItem => quickSlots[currentIndex];
    protected void BaseInit() => quickSlots = new T[5];
    protected void Notify() { }
    public void AddItemToInventory(T item) => items.Add(item);
    public void AddToQuickAccess(T item) => quickSlots[currentIndex] = item;
    public void RemoveFromInventory(T item) { items.Remove(item); if (ReferenceEquals(CurrentItem, item)) quickSlots[currentIndex] = null; }
    public void TopUpCurrentItem(int quantity) { if (CurrentItem != null) CurrentItem.quantity += quantity; }
    public abstract void UseItem(T item);
}
public class FakeSpellInventory : ISpellInventory
{
    public SpellData Selected = new SpellData { itemSO = new SpellProjectileSO() };
    public SpellData CurrentItem => Selected;
    public readonly Dictionary<SpellProjectileSO, SpellData> Known = new Dictionary<SpellProjectileSO, SpellData>();
    public int Selections;
    public bool Available;
    public bool HasAvailableSpells => Available;
    public int RandomSelections;
    public bool TrySelectRandomSpell() { RandomSelections++; return Available; }
    public void SelectSpell(SpellProjectileSO spell)
    {
        Selections++;
        if (ReferenceEquals(Selected?.itemSO, spell)) return;
        if (Selected?.itemSO is SpellProjectileSO old) Known[old] = Selected;
        if (!Known.TryGetValue(spell, out var data)) Known[spell] = data = new SpellData { itemSO = spell };
        Selected = data;
    }
    public void TopUpCurrentItem(int quantity) => Selected.quantity += quantity;
}
public class FakeEmitter : IEmitter
{
    public bool IsEmitting { get; set; }
    public int Starts;
    public int Ends;
    public void StartEmit() { Starts++; IsEmitting = true; }
    public void EndEmit() { Ends++; IsEmitting = false; }
}
public class EnemyServiceLocator : UnityEngine.MonoBehaviour
{
    public readonly FakeEnemyFov fovController = new FakeEnemyFov();
    public readonly FakeLifecycle lifecycle = new FakeLifecycle();
    public int Initializations;
    public void Init() => Initializations++;
}
public class FakeEnemyFov { public IDamagable Target; public void SetLockedTarget(IDamagable target) => Target = target; }
public class FakeLifecycle { public int Deaths; public void PerformDeath() => Deaths++; }
public interface IModifiedStat { }
public enum StatType { Health }
public enum ModifiedModelType { Health }
public enum OperationType { Positive, Negative }
public class PlayerServiceLocator : UnityEngine.MonoBehaviour { }
public class FakePlayer { public PlayerServiceLocator serviceLocator = new PlayerServiceLocator(); }
public class GameRunner { public static GameRunner Instance = new GameRunner(); public FakePlayer Player = new FakePlayer(); }
