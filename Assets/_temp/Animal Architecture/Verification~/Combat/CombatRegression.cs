using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Исполняются реальные контроллеры и общая очередь. Animator, физика и аудио заменены тестовыми зависимостями.
namespace UnityEngine
{
    public class MonoBehaviour
    {
        public string name="Test";
        public readonly List<IEnumerator> routines=new List<IEnumerator>();
        public Coroutine StartCoroutine(IEnumerator routine) { routine.MoveNext();routines.Add(routine);return new Coroutine(); }
        public void Tick() { foreach(var r in routines.ToArray())if(!r.MoveNext())routines.Remove(r); }
        public void StopAllCoroutines() { foreach(var r in routines)(r as IDisposable)?.Dispose();routines.Clear(); }
    }
    public class Coroutine { }
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s){} }
    public class MinAttribute : Attribute { public MinAttribute(float v) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class Transform { public Vector3 position; }
    public struct Vector3 { public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}public static float Distance(Vector3 a,Vector3 b)=>(float)Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)+(a.z-b.z)*(a.z-b.z)); }
    public class StateMachineBehaviour
    {
        public virtual void OnStateEnter(Animator a,AnimatorStateInfo s,int layer){}
        public virtual void OnStateUpdate(Animator a,AnimatorStateInfo s,int layer){}
        public virtual void OnStateExit(Animator a,AnimatorStateInfo s,int layer){}
    }
    public struct AnimatorStateInfo { public float normalizedTime; }
    public class Animator
    {
        public bool applyRootMotion; public float speed=1,weight;
        public readonly Dictionary<Type,object> components=new Dictionary<Type,object>();
        public T GetComponent<T>() => (T)components[typeof(T)];
        public T GetComponentInChildren<T>() => GetComponent<T>();
        public void SetLayerWeight(int layer,float value){weight=value;}
    }
    public class AnimationClip { public float length=1; }
    public static class Time { public static float time;public static float deltaTime=0.05f;public static int frameCount; }
    public static class Debug { public static void Log(object s,object ctx=null) { } }
    public static class Mathf { public static float Max(float a,float b)=>Math.Max(a,b);public static float Clamp(float v,float a,float b)=>Math.Max(a,Math.Min(v,b));public static int Clamp(int v,int a,int b)=>Math.Max(a,Math.Min(v,b)); }
    public static class Random { public static float value=>0.5f;public static int Range(int a,int b)=>a;public static float Range(float a,float b)=>a; }
}
public enum BalanceDamageType { None,Low,High }
public class StatusEffectData { }
public enum OperationType { Negative }
public enum CharacterType { Player,Enemy }
namespace Unity.VisualScripting { }
public interface IDamagable { Transform GetOrigin();Transform GetAimTransform(); bool IsDamaged {get;} bool IsKnockedOut {get;} bool IsDead {get;} }
public class Damage : IDamagable { public Transform origin=new Transform();public Transform GetOrigin()=>origin;public Transform GetAimTransform()=>origin; public bool IsDamaged {get;set;} public bool IsKnockedOut {get;set;} public bool IsDead {get;set;} }
public class AnimationInfoSO { public AnimationClip clip=new AnimationClip();public float hitStartFrame=0.2f,hitEndFrame=0.4f,animationSpeed=1,audioStartTime; }
public class WeaponAttack { public float minAttackDistance,maxAttackDistance=1.7f;public bool IsInRange(float d)=>d>=minAttackDistance&&d<=maxAttackDistance&&maxAttackDistance>0; public AnimationInfoSO animationInfo=new AnimationInfoSO();public DamageData damageData;public float staminaPenalty=1; }
public class AttackSO { public List<WeaponAttack> attackList=new List<WeaponAttack>();public WeaponAttack powerAttack; }
public class WeaponSO { public AttackSO attackSet; }
public interface IWeapon { void SelectAttack(int index);void GetPowerAttack(WeaponAttack attack);WeaponSO WeaponData();void CancelAttack(); }
public interface IShield { void PerformDefence();void CancelDefence(); }
public interface IWeaponSetter { IWeapon CurrentWeapon {get;} IShield ShieldWeapon {get;} }
public class Weapon : IWeapon
{
    public WeaponSO data=new WeaponSO();public int index=-1,cancels;public WeaponAttack power;
    public void SelectAttack(int index){this.index=index;}public void GetPowerAttack(WeaponAttack a){power=a;}public WeaponSO WeaponData()=>data;public void CancelAttack(){cancels++;}
}
public class Inventory : IWeaponSetter { public IWeapon CurrentWeapon {get;set;} public IShield ShieldWeapon {get;set;} }
public class BaseHumanoidAnimatorController { public string state;public void OverrideAttack(WeaponAttack a,string state){this.state=state;} }
public static class AnimatorParameters { public const float transitionSpeed=0.2f; }
public class DamageCollider
{
    public bool active;public int opens,closes;public DamageData lastDamage;
    public void Init(){active=false;}public void DisableCollider(){active=false;closes++;}
    public void EnableCollider(DamageData data,List<CharacterType> ignored,IAttackSource src){active=true;opens++;lastDamage=data;}
}
public interface IAttackSource { List<CharacterType> TargetsToIgnore {get;} }
public class Source : IAttackSource { public List<CharacterType> TargetsToIgnore {get;}=new List<CharacterType>(); }
public class AnimalMotor { public bool StopMove,BlockRotation,rootMotion,IsSprinting;public void ResetSprint(){IsSprinting=false;}public void ResetLockTarget(){}public void SetLockTarget(Transform t){}public void RotateToTarget(Vector3 p){}public bool TryMoveTo(Vector3 p)=>true;public void StopMovement(){}public void SetAttackMotion(Animator a,bool active){rootMotion=active;} }
public class AnimalAnimatorController
{
    private Animator animator=new Animator();public float time;public bool pending;public int plays,finishes;
    public AnimalAttackBehaviour behaviour=new AnimalAttackBehaviour();
    public Animator Animator()=>animator;public void InitCombat(){}
    public bool PlayAttack(WeaponAttack a){plays++;time=0;pending=true;animator.weight=1;return true;}
    public void EnterPending(){if(!pending)return;pending=false;behaviour.OnStateEnter(animator,new AnimatorStateInfo(),1);}
    public void Exit(){behaviour.OnStateExit(animator,new AnimatorStateInfo{normalizedTime=time},1);}
    public void FinishAttack(){finishes++;animator.speed=1;animator.weight=0;}
    public void CancelAttack(){FinishAttack();animator.applyRootMotion=false;pending=false;}
}
public class Stat { public float CurrentMax=100;public int changes;public void ChangeCurrent(float amount,OperationType operation){changes++;} }
public class CharacterStatsController { public Stat Stamina=new Stat(),Strength=new Stat(); }
public class CharacterAudioManager { public int normal,power;public void PlayAttack(){normal++;}public void PlayPowerAttack(){power++;} }

public static class CombatRegression
{
    private static int checks;
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    private static void Set(object o,string name,object value){o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,value);}
    private static void Bind(AnimalCombatController combat,AnimalAnimatorController animation,AnimalMotor motor,CharacterStatsController stats,IDamagable damage,CharacterAudioManager audio)
    {
        var map=animation.Animator().components;
        map[typeof(AnimalCombatController)]=combat;map[typeof(AnimalMotor)]=motor;map[typeof(CharacterStatsController)]=stats;
        map[typeof(IDamagable)]=damage;map[typeof(CharacterAudioManager)]=audio;
    }
    private static void Step(AnimalCombatController combat,AnimalAnimatorController animation,float time)
    {
        Time.frameCount++;Time.time+=0.05f;animation.EnterPending();animation.time=time;
        animation.behaviour.OnStateUpdate(animation.Animator(),new AnimatorStateInfo{normalizedTime=time},1);
    }
    private static void Finish(AnimalCombatController combat,AnimalAnimatorController animation)
    {
        Step(combat,animation,1);animation.Exit();animation.EnterPending();
    }
    private static void Human()
    {
        var set=new AttackSO();var a=new WeaponAttack();var b=new WeaponAttack();var power=new WeaponAttack();set.attackList.Add(a);set.attackList.Add(b);set.powerAttack=power;
        var weapon=new Weapon();weapon.data.attackSet=set;var inventory=new Inventory{CurrentWeapon=weapon};var damage=new Damage();var animation=new BaseHumanoidAnimatorController();
        var combat=new BaseHumanoidCombatController();combat.Init(inventory,animation,damage);int ended=0;combat.OnAttackEnd+=()=>ended++;
        Check(combat.AttackSet==set,"Human must retain current weapon's attack set");
        combat.PerformAttack();Check(combat.IsAttacking&&combat.CurrentAttack==a&&weapon.index==0&&animation.state=="Attack_0","Human attack selection changed");
        combat.PerformAttack();combat.EndAttack();Check(ended==1&&combat.CurrentAttack==b&&weapon.index==1&&animation.state=="Attack_1","Queued human second attack failed");
        combat.EndAttack();Check(ended==2&&!combat.IsAttacking,"Human combo must finish after last queued hit");
        combat.PerformPowerAttack();Check(combat.IsAttacking&&weapon.power==power&&animation.state=="Power_Attack","Human power attack changed");combat.EndAttack();
        combat.IsShieldRaised=true;combat.PerformAttack();Check(!combat.IsAttacking,"Shield must still block human attacks");combat.IsShieldRaised=false;
        damage.IsDamaged=true;combat.PerformAttack();Check(!combat.IsAttacking,"Stagger must suppress attacks");damage.IsDamaged=false;
        combat.PerformAttack(true);combat.PerformAttack(true);Time.time+=1;combat.EndAttack();Check(!combat.IsAttacking,"Expired input buffer must not start queued strike");
        combat.PerformAttack(true,_=>false);Check(!combat.IsAttacking,"Range predicate must reject combo start");
        combat.PerformAttack();damage.IsDead=true;combat.EndAttack();Check(!combat.IsAttacking&&weapon.cancels>0,"Death must cancel weapon hit");damage.IsDead=false;
        combat.PerformAttack();combat.ForceAttackCancel();Check(!combat.IsAttacking&&combat.CurrentAttack==null,"Forced cancellation must clear queue selection");
    }
    private static void Animal()
    {
        Time.time=0;Time.frameCount=0;var set=new AttackSO();set.attackList.Add(new WeaponAttack());set.powerAttack=new WeaponAttack();set.powerAttack.damageData.damageMultiplier=0.5f;
        var hit=new DamageCollider();var motor=new AnimalMotor();var animation=new AnimalAnimatorController();var stats=new CharacterStatsController();var damage=new Damage();var audio=new CharacterAudioManager();
        var combat=new AnimalCombatController();Set(combat,"attackSet",set);Set(combat,"damageCollider",hit);Set(combat,"baseDamage",5f);combat.Init(motor,animation,stats,damage,new Source());Bind(combat,animation,motor,stats,damage,audio);
        int ended=0;combat.OnAttackEnd+=()=>ended++;
        combat.PerformAttack();animation.EnterPending();Check(combat.IsAttacking&&motor.StopMove&&motor.BlockRotation&&motor.rootMotion,"Animal attack must lock navigation and enable attack motion");
        Step(combat,animation,0.1f);Check(hit.opens==0,"Hit window opened early");Step(combat,animation,0.2f);Check(hit.active&&hit.opens==1&&hit.lastDamage.finalDamage==5,"Normal hit damage or start time incorrect");
        Step(combat,animation,0.3f);Check(hit.opens==1,"Hit window reopened while active");Step(combat,animation,0.4f);Check(!hit.active,"Hit window must close");Step(combat,animation,0.8f);Check(hit.opens==1,"Hit window must never reopen after its end");
        Step(combat,animation,1);
        Check(combat.IsAttacking&&ended==0&&motor.StopMove&&animation.Animator().applyRootMotion,"Normalized time must not complete strike before OnStateExit");
        animation.Exit();Check(!combat.IsAttacking&&ended==1&&!motor.rootMotion&&!motor.StopMove&&!motor.BlockRotation,"Attack completion must release movement and close collider");
        Check(animation.Animator().weight==0&&!animation.Animator().applyRootMotion,"Exit must release combat layer and root motion so locomotion can animate");
        Check(audio.normal==1&&stats.Stamina.changes==1,"Attack audio and stamina must fire once");
        combat.PerformPowerAttack();Step(combat,animation,0.25f);Check(hit.lastDamage.finalDamage==7.5f&&audio.power==1,"Power multiplier must use shared damage calculation");
        damage.IsDamaged=true;Step(combat,animation,0.3f);Check(!combat.IsAttacking&&!hit.active&&ended==1,"Stagger must cancel rather than complete strike");animation.Exit();Check(!motor.rootMotion&&!motor.StopMove&&animation.Animator().weight==0,"Interrupted exit must release layer and motion");damage.IsDamaged=false;
        combat.PerformAttack(true);combat.PerformAttack(true);Finish(combat,animation);Check(combat.IsAttacking&&animation.plays==4,"Animal combo must loop its list through the same queue");
        Step(combat,animation,0.2f);Finish(combat,animation);Check(!combat.IsAttacking&&ended==3,"Animal queued series must finish cleanly");
        combat.PerformAttack();Step(combat,animation,0.2f);typeof(AnimalCombatController).GetMethod("OnDisable",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(combat,null);
        Check(!combat.IsAttacking&&!hit.active&&!motor.StopMove&&!motor.BlockRotation&&!motor.rootMotion,"Disable must cancel all active attack resources");
    }
    private static void Series()
    {
        var owner=new MonoBehaviour();var set=new AttackSO();set.attackList.Add(new WeaponAttack());var weapon=new Weapon();weapon.data.attackSet=set;
        var combat=new BaseHumanoidCombatController();combat.Init(new Inventory{CurrentWeapon=weapon},new BaseHumanoidAnimatorController(),new Damage());
        var actions=new MeleeAICombatActions(owner);int finished=0;Time.time=0;
        actions.StartMelee(combat,3,_=>true,()=>finished++);
        combat.EndAttack();owner.Tick();combat.EndAttack();owner.Tick();combat.EndAttack();owner.Tick();
        Check(finished==1&&!combat.IsAttacking,"Shared AI series must execute exact requested length");
        actions.StartMelee(combat,3,_=>true,()=>finished++);actions.CancelMelee();owner.StopAllCoroutines();combat.ForceAttackCancel();
        actions.StartMelee(combat,1,_=>true,()=>finished++);combat.EndAttack();owner.Tick();Check(finished==2,"Cancelled series must remove event subscriptions");
    }
    private static void State()
    {
        Time.time=0;Time.frameCount=0;var data=new CharacterBehaviourStatsSO();var handler=new EnemyCombatHandler(data,new CharacterStatsController());
        var set=new AttackSO();set.attackList.Add(new WeaponAttack());set.powerAttack=new WeaponAttack{minAttackDistance=3,maxAttackDistance=7};
        var hit=new DamageCollider();var motor=new AnimalMotor();var animation=new AnimalAnimatorController();var damage=new Damage();var combat=new AnimalCombatController();
        Set(combat,"attackSet",set);Set(combat,"damageCollider",hit);Set(combat,"baseDamage",5f);var stats=new CharacterStatsController();combat.Init(motor,animation,stats,damage,new Source());Bind(combat,animation,motor,stats,damage,new CharacterAudioManager());
        var target=new Damage();target.origin.position=new Vector3(0,0,1.5f);
        var ctx=new AnimalEnemyBrainContext{motor=motor,combat=combat,stateTracker=new EnemyStateTracker{combatHandler=handler}};ctx.fov.currentTarget=target;
        var state=new AnimalEnemyCombatState();state.Init(ctx);state.Enter();
        Check(state.Run()==AIStateResult.None&&combat.IsAttacking,"Animal state must start melee through common interface");
        target.origin.position=new Vector3(0,0,4);Finish(combat,animation);state.Tick();
        Check(!combat.IsAttacking&&handler.IsAttackCooldownActive,"Combo must check updated range and begin shared cooldown");
        state.Run();Check(!combat.IsAttacking,"Cooldown must prevent immediate repeat");
        state.Exit();state.Enter();state.Run();Check(!combat.IsAttacking,"Leaving and re-entering state must not clear cooldown");
        Time.time+=3;target.origin.position=new Vector3(0,0,1.5f);state.Run();Check(combat.IsAttacking,"Cooldown expiry must resume attacks");
        ctx.fov.currentTarget=null;Check(state.Run()==AIStateResult.Idle,"Lost target must exit combat");state.Exit();Check(!combat.IsAttacking&&!hit.active,"Exit must cancel series and hit volume");
        ctx.fov.currentTarget=target;state.Enter();target.origin.position=new Vector3(0,0,6);Check(state.Run()==AIStateResult.Chase,"Distant target must restart chase");state.Exit();
        data.initialPoweAttackChance=1;handler=new EnemyCombatHandler(data,new CharacterStatsController());ctx.stateTracker.combatHandler=handler;target.origin.position=new Vector3(0,0,4);state.Enter();state.Run();Check(combat.CurrentAttack==set.powerAttack,"Power attack must use its own distance interval");state.Exit();
        target.origin.position=new Vector3(0,0,1.5f);Time.time+=3;state.Enter();state.Run();Check(combat.CurrentAttack==set.attackList[0],"Power attack must fall back to ordinary strike below its minimum distance");state.Exit();
    }
    public static int Main(){Human();Animal();Series();State();Console.WriteLine("PASS: "+checks+" combat assertions on real human/animal controllers and shared queue; Animator, physics and audio are test doubles.");return 0;}
}

public class CharacterBehaviourStatsSO {public float attackTransitionChance=1f; public float dodgeChanceMultiplier=0f; public float emitAttackRange=0f; public float initialDodgeChance=0f; public float initialPoweAttackChance=0f; public float maxCombatCooldown=2f; public float maxDistanceInCombat=5f; public int maxPunchesCount=2; public float minCombatCooldown=2f; public int minPunchesCount=2; public float powerAttackChanceMultiplier=0f; public float strafeChance=1f; public float targetLockOnDistance=0f;}
public enum AIStateResult { None,Idle,Patrol,Chase,Attack,Wait,MoveToStartPosition,Strafe }
public class FOV { public IDamagable currentTarget;public bool visible=true;public bool IsTargetVisible()=>visible; }
public class EnemyStateTracker { public EnemyCombatHandler combatHandler; }
public class AnimalEnemyBrainContext { public Transform self=new Transform();public AnimalMotor motor;public IMeleeCombat combat;public EnemyStateTracker stateTracker;public FOV fov=new FOV(); }
