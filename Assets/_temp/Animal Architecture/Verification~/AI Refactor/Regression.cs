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
    public class RangeAttribute : Attribute { public RangeAttribute(float a,float b){} }
    public class MinAttribute : Attribute { public MinAttribute(float v) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class Transform { public Vector3 position; }
    public struct Vector2 { public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;} public static implicit operator Vector2(Vector3 p)=>new Vector2(p.x,p.z); }
    public struct Vector3 { public static Vector3 zero=>new Vector3();public float x,y,z;
    public Vector3 normalized { get {float m=(float)Math.Sqrt(x*x+y*y+z*z);return m>0?new Vector3(x/m,y/m,z/m):zero;} }
    public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z); public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}public static float Distance(Vector3 a,Vector3 b)=>(float)Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)+(a.z-b.z)*(a.z-b.z)); }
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
        public T GetComponent<T>() {if(components.TryGetValue(typeof(T),out var v))return (T)v;foreach(var value in components.Values)if(value is T matched)return matched;return default(T);}
        public T GetComponentInChildren<T>() => GetComponent<T>();
        public void SetLayerWeight(int layer,float value){weight=value;}
    }
    public class AnimationClip { public float length=1; }
    public static class Time { public static float time;public static float deltaTime=0.05f;public static int frameCount; }
    public static class Debug { public static void Log(object s,object ctx=null) { } }
    public static class Mathf { public static float Clamp01(float v)=>Clamp(v,0,1);public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t); public static float Max(float a,float b)=>Math.Max(a,b);public static float Clamp(float v,float a,float b)=>Math.Max(a,Math.Min(v,b));public static int Clamp(int v,int a,int b)=>Math.Max(a,Math.Min(v,b)); }
    public static class Random { public static float sample=0.5f;public static float value=>sample;public static int Range(int a,int b)=>a;public static float Range(float a,float b)=>a; }
}
public enum BalanceDamageType { None,Low,High }
public class StatusEffectData { }
public enum OperationType { Negative }
public enum CharacterType { Player,Enemy }
namespace Unity.VisualScripting { }
public interface IDamagable { Transform GetOrigin();Transform GetAimTransform(); bool IsDamaged {get;} bool IsKnockedOut {get;} bool IsDead {get;} bool CanPlayDamagedAnimation {get;set;} }
public class Damage : IDamagable { public bool CanPlayDamagedAnimation {get;set;} public Transform origin=new Transform();public Transform GetOrigin()=>origin;public Transform GetAimTransform()=>origin; public bool IsDamaged {get;set;} public bool IsKnockedOut {get;set;} public bool IsDead {get;set;} }
public class AnimationInfoSO { public AnimationClip clip=new AnimationClip();public float hitStartFrame=0.2f,hitEndFrame=0.4f,animationSpeed=1,audioStartTime; }
public class WeaponAttack { public float minAttackDistance,maxAttackDistance=1.7f;public bool IsInRange(float d)=>d>=minAttackDistance&&d<=maxAttackDistance&&maxAttackDistance>0; public AnimationInfoSO animationInfo=new AnimationInfoSO();public DamageData damageData;public float staminaPenalty=1; }
public class AttackSO { public List<WeaponAttack> attackList=new List<WeaponAttack>();public WeaponAttack powerAttack; }
public class WeaponSO { public AttackSO attackSet; }
public interface IWeapon { void SelectAttack(int index);void GetPowerAttack(WeaponAttack attack);WeaponSO WeaponData();void CancelAttack();void PerformAttack();void PlaySwing(); }
public interface IShield { void PerformDefence();void CancelDefence(); }
public interface IWeaponSetter { IWeapon CurrentWeapon {get;} IShield ShieldWeapon {get;} }
public class Weapon : IWeapon
{
    public int hits,swings;public void PerformAttack(){hits++;}public void PlaySwing(){swings++;}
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
public class AnimalMotor : IAIMovement, IRootMotionMovement { public bool StopMove {get;set;}public bool BlockRotation {get;set;}public bool IsSprinting {get;set;}public bool rootMotion;public float pathDistance=1;public int stops,rotations;
public void MoveCharacter(Vector3 p){}public bool TryMoveTo(Vector3 p,out float distance){distance=pathDistance;return true;}public void RotateToDirection(Vector3 p){}public void ResetSprint(){IsSprinting=false;}public void ResetLockTarget(){}public void SetLockTarget(Transform t){}public void RotateToTarget(Vector3 p){rotations++;}public bool TryMoveTo(Vector3 p)=>true;public void StopMovement(){stops++;}public void SetAttackMotion(Animator a,bool active){rootMotion=active;} }
public class AnimalAnimatorController : IAnimationLayerController
{
    public void FinishLayer(int layer){animator.weight=0;}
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
public class HealthModel {public float Current=100,CurrentMax=100;}
public class CharacterStatsController : IAnimationStats {public HealthModel Health=new HealthModel();public float PushStaminaPenalty=>1;public void SpendStamina(float amount)=>Stamina.ChangeCurrent(amount,OperationType.Negative); public Stat Stamina=new Stat(),Strength=new Stat(); }
public class CharacterAudioManager : ICharacterAudio {public void PlayAlert(){}public void PlaySpecialAction(){} public int normal,power;public void PlayAttack(){normal++;}public void PlayPowerAttack(){power++;} }

public static class CombatRegression
{
    private static int checks;
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    private static void Set(object o,string name,object value){o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,value);}
    private static void Bind(AnimalCombatController combat,AnimalAnimatorController animation,AnimalMotor motor,CharacterStatsController stats,IDamagable damage,CharacterAudioManager audio)
    {
        var map=animation.Animator().components;
        map[typeof(IAnimationLayerController)]=animation;map[typeof(AnimalCombatController)]=combat;map[typeof(AnimalMotor)]=motor;map[typeof(CharacterStatsController)]=stats;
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
        var combat=new AnimalCombatController();Set(combat,"attackSet",set);Set(combat,"damageCollider",hit);Set(combat,"baseDamage",5f);combat.Init(motor,animation,stats,damage,new Source(),audio);Bind(combat,animation,motor,stats,damage,audio);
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
        Set(combat,"attackSet",set);Set(combat,"damageCollider",hit);Set(combat,"baseDamage",5f);var stats=new CharacterStatsController();var audio=new CharacterAudioManager();combat.Init(motor,animation,stats,damage,new Source(),audio);Bind(combat,animation,motor,stats,damage,new CharacterAudioManager());
        var target=new Damage();target.origin.position=new Vector3(0,0,1.5f);
        var ctx=new AnimalEnemyBrainContext{motor=motor,combat=combat,stateTracker=new EnemyStateTracker{combatHandler=handler}};ctx.fov.currentTarget=target;
        var state=new AnimalEnemyCombatState();state.Init(ctx);state.Enter();
        Check(state.Run()==AIStateResult.None&&combat.IsAttacking,"Animal state must start melee through common interface");
        target.origin.position=new Vector3(0,0,4);Finish(combat,animation);state.Tick();
        Check(!combat.IsAttacking&&handler.IsAttackCooldownActive,"Combo must check updated range and begin shared cooldown");
        state.Run();Check(!combat.IsAttacking,"Cooldown must prevent immediate repeat");
        state.Exit();state.Enter();state.Run();Check(!combat.IsAttacking,"Leaving and re-entering state must not clear cooldown");
        Time.time+=3;state.Tick();target.origin.position=new Vector3(0,0,1.5f);state.Run();Check(combat.IsAttacking,"Cooldown expiry must resume attacks");
        ctx.fov.currentTarget=null;Check(state.Run()==AIStateResult.Idle,"Lost target must exit combat");state.Exit();Check(!combat.IsAttacking&&!hit.active,"Exit must cancel series and hit volume");
        ctx.fov.currentTarget=target;state.Enter();target.origin.position=new Vector3(0,0,6);Check(state.Run()==AIStateResult.Chase,"Distant target must restart chase");state.Exit();
        data.initialPoweAttackChance=1;handler=new EnemyCombatHandler(data,new CharacterStatsController());ctx.stateTracker.combatHandler=handler;target.origin.position=new Vector3(0,0,4);state.Enter();state.Run();Check(combat.CurrentAttack==set.powerAttack,"Power attack must use its own distance interval");state.Exit();
        target.origin.position=new Vector3(0,0,1.5f);Time.time+=3;state.Enter();state.Run();Check(combat.CurrentAttack==set.attackList[0],"Power attack must fall back to ordinary strike below its minimum distance");state.Exit();
    }
    private class ActionAnimator : ISpecialActionAnimator
    {
        public bool IsSpecialActionInProgress {get;set;}public int plays;
        public bool TryPlaySpecialAction(){plays++;IsSpecialActionInProgress=true;return true;}
    }
    private class IdleContext : EnemyStateContext {}
    private static void Idle()
    {
        Time.time=0;Time.deltaTime=0.05f;
        var data=new CharacterBehaviourStatsSO();var fov=new FOV();var action=new ActionAnimator();
        var ctx=new IdleContext {Motor=new AnimalMotor(),fov=fov,SpecialActionAnimator=action,
            IdleHandler=new EnemyIdleHandler(data),CombatHandler=new EnemyCombatHandler(data,new CharacterStatsController())};
        var idle=new AnimalEnemyIdleState();idle.Init(ctx);idle.Enter();
        Set(idle,"specialActionChance",0f);
        for(int i=0;i<10;i++)idle.Run();
        Check(fov.checks==10,"Disabled special actions must not suppress base Idle search");
        AIStateResult result=AIStateResult.None;for(int i=0;i<12;i++)result=idle.Run();
        Check(result==AIStateResult.Patrol,"Disabled special actions must not suppress base Idle timer");
        idle.Enter();action.IsSpecialActionInProgress=true;
        for(int i=0;i<24;i++)result=idle.Run();
        Check(result==AIStateResult.None&&fov.checks>=24,"Active special action delays patrol but not target search");
        fov.currentTarget=new Damage();Check(idle.Run()==AIStateResult.Chase,"Target must interrupt special action waiting");
        fov.currentTarget=null;action.IsSpecialActionInProgress=false;Check(idle.Run()==AIStateResult.Patrol,"Idle resumes patrol after special action exits");
        idle.Enter();Set(idle,"specialActionChance",1f);Set(idle,"timeUntilSpecialAction",0f);idle.Run();
        Check(action.plays==1,"Animal extension must start action through animator interface");
        idle.Run();Check(action.plays==1,"Active special action must not restart each frame");
    }
    private static void HumanStates()
    {
        Time.time=0;Time.deltaTime=0.05f;
        var data=new CharacterBehaviourStatsSO();data.aggression=1;var weapon=new Weapon();weapon.data.attackSet=new AttackSO();weapon.data.attackSet.attackList.Add(new WeaponAttack());
        var combat=new BaseHumanoidCombatController();combat.Init(new Inventory{CurrentWeapon=weapon},new BaseHumanoidAnimatorController(),new Damage());
        var defense=new Defense();var context=new EnemyBrainContext{Combat=combat,Defense=defense,CombatHandler=new EnemyCombatHandler(data,new CharacterStatsController())};
        var target=new Damage();target.origin.position=new Vector3(0,0,1.5f);context.perception.currentTarget=target;
        var melee=new EnemyMeleeAttackState();melee.Init(context);melee.Enter();
        Check(melee.Run()==AIStateResult.None&&combat.IsAttacking,"Human melee must use common executor and start series");
        combat.EndAttack();melee.Tick();combat.EndAttack();melee.Tick();melee.Tick();
        Check(!combat.IsAttacking&&context.CombatHandler.IsAttackCooldownActive,"Human melee series must enter cooldown");
        Check(context.motor.localMoves>0&&!defense.active,"Human cooldown must preserve retreat without forcing defence at full health");
        melee.Exit();melee.Enter();melee.Run();Check(!combat.IsAttacking,"Human state reentry must preserve cooldown");
        Time.time+=4;melee.Tick();melee.Run();Check(combat.IsAttacking,"Human melee must resume after cooldown");
        melee.Exit();Check(!combat.IsAttacking&&!defense.active,"Human exit must cancel attack and release defense");
        context.navigation.reachable=false;Time.time+=3;melee.Enter();Check(melee.Run()==AIStateResult.Wait,"Unreachable human target must enter wait");melee.Exit();context.navigation.reachable=true;
        data.maxDistanceInCombat=20;data.emitAttackRange=10;context.CombatHandler=new EnemyCombatHandler(data,new CharacterStatsController());
        var emitter=new Emitter();var inventory=new SpellInventory();context.emitter=emitter;context.spellInventory=inventory;target.origin.position=new Vector3(0,0,6);
        var mixed=new EnemyMixedCombatState();mixed.Init(context);mixed.Enter();mixed.Run();
        Check(emitter.starts==1&&emitter.IsEmitting,"Mixed combat must retain ranged spell branch");
        mixed.Exit();Check(!emitter.IsEmitting&&emitter.ends>0,"Mixed combat exit must cancel emitter");
        Time.time+=3;context.CombatHandler=new EnemyCombatHandler(data,new CharacterStatsController());inventory.available=false;
        mixed.Enter();mixed.Run();Check(emitter.starts==1,"Missing spells must not emit or dereference inventory contents");mixed.Exit();
        inventory.available=true;context.CombatHandler=new EnemyCombatHandler(data,new CharacterStatsController());
        var mage=new EnemyMageAttackState();mage.Init(context);mage.Enter();mage.Run();Check(emitter.starts==2,"Mage must keep spell attack execution");mage.Exit();
        Check(!emitter.IsEmitting,"Mage exit must end interrupted cast");
        Time.time+=3;context.Combat=null;context.CombatHandler=new EnemyCombatHandler(data,new CharacterStatsController());
        mage.Enter();mage.Run();Check(emitter.starts==3,"Ranged role must not require a melee controller");mage.Exit();
        Check(!emitter.IsEmitting,"Ranged-only role must cancel casting without melee dependency");
    }
    private static void NavigationStates()
    {
        Time.time=0;Time.deltaTime=0.05f;var data=new CharacterBehaviourStatsSO();var target=new Damage();
        var human=new EnemyBrainContext{WaitHandler=new EnemyWaitForTargetHandler(data)};human.navigation.reachable=false;human.perception.currentTarget=target;
        var humanWait=new EnemyWaitForTargetState();humanWait.Init(human);humanWait.Enter();AIStateResult result=AIStateResult.None;
        for(int i=0;i<4;i++){result=humanWait.Run();Time.time+=0.05f;}
        Check(result==AIStateResult.MoveToStartPosition,"Human wait timeout must return home");
        human.navigation.reachable=true;Check(humanWait.Run()==AIStateResult.Chase,"Human reachable target must restart chase");
        human.perception.currentTarget=null;Check(humanWait.Run()==AIStateResult.Idle,"Missing wait target must return idle");humanWait.Exit();
        Time.time=0;var animal=new AnimalEnemyBrainContext{motor=new AnimalMotor(),WaitHandler=new EnemyWaitForTargetHandler(data)};animal.fov.currentTarget=target;animal.navigation.reachable=false;
        var animalWait=new AnimalEnemyWaitForTargetState();animalWait.Init(animal);animalWait.Enter();
        for(int i=0;i<4;i++){result=animalWait.Run();Time.time+=0.05f;}
        Check(result==AIStateResult.MoveToStartPosition,"Animal wait timer must advance between path checks");
        Check(animal.navigation.queries<human.navigation.queries,"Animal path check interval must remain throttled");
        Time.time+=0.3f;animal.navigation.reachable=true;Check(animalWait.Run()==AIStateResult.Chase,"Animal reachable target must restart chase");animalWait.Exit();
        var humanHome=new EnemyMoveToDefaultPositionState();humanHome.Init(human);humanHome.Enter();
        human.navigation.reachable=false;Check(humanHome.Run()==AIStateResult.Patrol,"Blocked human home path must return patrol");
        human.navigation.reachable=true;human.navigation.reached=true;Check(humanHome.Run()==AIStateResult.Idle,"Human arrival must return idle");humanHome.Exit();
        var animalHome=new AnimalEnemyRunawayState();animalHome.Init(animal);animalHome.Enter();animal.navigation.active=false;
        Check(animalHome.Run()==AIStateResult.Patrol,"Interrupted animal home path must return patrol");
        animal.navigation.active=true;animal.fov.currentTarget=target;Check(animalHome.Run()==AIStateResult.Chase,"Animal must detect target while returning home");
        animal.navigation.reached=true;Check(animalHome.Run()==AIStateResult.Idle,"Animal arrival must return idle");animalHome.Exit();
        Check(!animal.motor.IsSprinting,"Animal home exit must reset sprint");
    }
    private static void Strafe()
    {
        Time.time=0;Time.deltaTime=0.05f;var data=new CharacterBehaviourStatsSO();var target=new Damage();target.origin.position=new Vector3(0,0,1.5f);
        var movement=new CombatMotor{CanMoveBackward=false};var context=new AnimalEnemyBrainContext{motor=new AnimalMotor(),movement=movement,StrafeHandler=new EnemyStrafeHandler(data)};context.fov.currentTarget=target;
        var state=new AnimalEnemyStrafeState();state.Init(context);state.Enter();
        Check(state.Run()==AIStateResult.None&&movement.strafes==1&&movement.strafing,"Animal must enter shared strafe state and start side movement");
        Time.deltaTime=6;Check(state.Run()==AIStateResult.Chase,"Shared strafe duration must return to chase");Time.deltaTime=.05f;state.Exit();
        Check(movement.strafeCoroutine==null&&!movement.strafing,"Strafe exit must release capability state");
        context.fov.currentTarget=target;state.Enter();target.IsDead=true;Check(state.Run()==AIStateResult.Idle,"Dead strafe target must return idle");state.Exit();target.IsDead=false;
        var set=new AttackSO();set.attackList.Add(new WeaponAttack());var hit=new DamageCollider();var animation=new AnimalAnimatorController();var damage=new Damage();var combat=new AnimalCombatController();
        var stats=new CharacterStatsController();var audio=new CharacterAudioManager();Set(combat,"attackSet",set);Set(combat,"damageCollider",hit);Set(combat,"baseDamage",5f);combat.Init(context.motor,animation,stats,damage,new Source(),audio);Bind(combat,animation,context.motor,stats,damage,audio);
        context.combat=combat;context.stateTracker=new EnemyStateTracker{combatHandler=new EnemyCombatHandler(data,stats)};
        var melee=new AnimalEnemyCombatState();melee.Init(context);melee.Enter();Check(melee.Run()==AIStateResult.Strafe,"Shared melee must select strafe when animal capability is present");melee.Exit();
        data.aggression=1;context.stateTracker.combatHandler=new EnemyCombatHandler(data,stats);melee.Enter();melee.Run();
        Finish(combat,animation);melee.Tick();Finish(combat,animation);melee.Tick();melee.Tick();
        Check(movement.strafeCoroutine==null&&movement.localMoves==0,"Animal cooldown must not force strafe outside aggression decision");
        Time.time+=4;melee.Tick();Check(movement.strafeCoroutine==null,"Cooldown completion must stop its side movement");melee.Exit();
    }
    private static void Aggression()
    {
        Time.time=0;Time.deltaTime=.1f;
        var data=new CharacterBehaviourStatsSO{aggression=1,minCombatCooldown=1,maxCombatCooldown=5,minPunchesCount=3,maxPunchesCount=3};
        var handler=new EnemyCombatHandler(data,new CharacterStatsController());
        for(int i=0;i<20;i++) Check(handler.GetNextDecision(true,false)==CombatTransition.Attack,"Maximum aggression must choose attack");
        data.aggression=0;
        Check(handler.GetNextDecision(true,false)==CombatTransition.Strafe,"Runtime aggression change must take effect without recreating handler");
        handler.ResetCombatState();
        Check(handler.GetNextDecision(true,true)==CombatTransition.Attack,"Combat reentry must not repeat strafe before attack");
        Check(handler.GetNextDecision(true,false)==CombatTransition.Strafe,"Minimum aggression may strafe again after an attack decision");
        handler.ResetCombatState(resetStrafeDecision:true);
        Check(handler.GetNextDecision(true,false)==CombatTransition.Strafe,"Idle reset starts a new encounter decision");
        Check(handler.GetNextDecision(true,false)==CombatTransition.Attack,"Minimum aggression must not circle forever");
        Check(handler.GetNextDecision(false,false)==CombatTransition.Attack,"Missing strafe capability must preserve attack");
        handler.SetStrafeBlocked(true);Check(handler.GetNextDecision(true,false)==CombatTransition.Attack,"Damage block must prevent strafe");handler.SetStrafeBlocked(false);
        foreach(float aggression in new[]{0f,.5f,1f})
        {
            Time.time=10;data.aggression=aggression;handler.StartAttackCooldown();
            float duration=3-2.8f*aggression;Time.time=10+duration-.01f;Check(handler.IsAttackCooldownActive,"Aggression cooldown must last until interpolated deadline");Time.time=10+duration;Check(!handler.IsAttackCooldownActive,"Aggression cooldown must finish at interpolated deadline");
            Check(handler.GetPunchesCount()==3,"Aggression must not change series length");
        }
        int previous=101;
        foreach(float aggression in new[]{0f,.5f,1f})
        {
            int strafes=0;data.aggression=aggression;
            for(int i=0;i<100;i++)
            {
                handler.ResetCombatState(resetStrafeDecision:true);UnityEngine.Random.sample=(i+.5f)/100f;
                if(handler.GetNextDecision(true,false)==CombatTransition.Strafe)strafes++;
            }
            Check(strafes<=previous,"Strafe frequency must decrease monotonically with aggression");
            Check(strafes==(int)((1-aggression)*100),"Deterministic rolls must match aggression-derived strafe chance");previous=strafes;
        }
        UnityEngine.Random.sample=.5f;handler.ResetCombatState(resetStrafeDecision:true);
        data.aggression=2;Check(handler.GetNextDecision(true,false)==CombatTransition.Attack,"Out-of-range aggression must clamp");
        data.minCombatCooldown=-3;data.maxCombatCooldown=-1;handler.StartAttackCooldown();Check(handler.IsAttackCooldownActive,"Old individual pause fields must not affect shared profile");
    }
    private static void DynamicAggression()
    {
        var data=new CharacterBehaviourStatsSO{aggression=.6f};var first=new AggressionHandler(data);var second=new AggressionHandler(data);
        Check(Math.Abs(first.Aggression-.6f)<.0001f,"Runtime aggression starts from profile");
        first.SetAggression(1);Check(first.Aggression==1&&second.Aggression==.6f&&data.aggression==.6f,"Runtime override must not change another actor or shared stats");
        first.ChangeAggression(-2);Check(first.Aggression==0,"Decreasing clamps to zero");first.ChangeAggression(2);Check(first.Aggression==1,"Increasing clamps to one");
        first.ResetAggression();data.aggression=.3f;Check(first.Aggression==.3f&&second.Aggression==.3f,"Reset follows profile changes");
        first.SetAggression(.8f);data.aggression=.1f;Check(first.Aggression==.8f&&second.Aggression==.1f,"Active runtime override stays local");
        var combat=new EnemyCombatHandler(data,new CharacterStatsController(),first);var strafe=new EnemyStrafeHandler(data,first);
        Time.time=0;first.SetAggression(1);combat.StartAttackCooldown();Time.time=.21f;Check(!combat.IsAttackCooldownActive,"Combat uses shared runtime aggression");
        strafe.SetNewMaxInStrafeTime();strafe.ResetStrafeState();Time.deltaTime=1;strafe.UpdateTimeInStrafeState();Check(strafe.IsStrafeTimeFinished(),"Strafe duration uses same runtime aggression");
        first.SetAggression(0);combat.StartAttackCooldown();Time.time+=1;Check(combat.IsAttackCooldownActive,"Runtime decrease lengthens next pause");
        strafe.SetNewMaxInStrafeTime();strafe.ResetStrafeState();strafe.UpdateTimeInStrafeState();Check(!strafe.IsStrafeTimeFinished(),"Runtime decrease lengthens next strafe");
        combat.ResetCombatState(resetStrafeDecision:true);Check(combat.GetNextDecision(true,false)==CombatTransition.Strafe,"Runtime low aggression selects strafe");
        Check(combat.GetNextDecision(true,false)==CombatTransition.Attack,"Runtime low aggression still returns to attack");
        first.SetAggression(1);Check(combat.GetNextDecision(true,false)==CombatTransition.Attack,"Runtime high aggression selects attack");
        first.ResetAggression();Check(first.Aggression==data.aggression,"Profile reset restores configured aggression");
    }
    private static void DefenceChance()
    {
        var stats=new CharacterStatsController();var data=new CharacterBehaviourStatsSO();
        var handler=new EnemyCombatHandler(data,stats);
        foreach(float health in new[]{100f,50f,10f})
        {
            stats.Health.Current=health;int defended=0;
            for(int i=0;i<100;i++)
            {
                UnityEngine.Random.sample=(i+.5f)/100f;
                handler.RollDefenceChance();if(handler.WillUseDefence())defended++;
            }
            Check(defended==(int)(100-health),"Defence frequency must increase as health falls");
        }
        stats.Health.CurrentMax=0;handler.RollDefenceChance();Check(!handler.WillUseDefence(),"Invalid max health must disable defence");
        stats.Health.CurrentMax=100;stats.Health.Current=10;UnityEngine.Random.sample=.5f;
        var defence=new Defense();var context=new EnemyBrainContext {CombatHandler=handler,Defense=defence};
        var state=new EnemyMeleeAttackState();state.Init(context);state.Enter();defence.SetDefense(true);
        Check(handler.WillUseDefence(),"Low-health fixture must select defence");
        state.Exit();Check(!defence.active,"Combat exit must release defence regardless of saved choice");
    }
    private class ChaseContext : IChaseStateContext
    {
        public Transform self {get;}=new Transform();
        public AnimalMotor motor=new AnimalMotor();
        public IAIMovement Motor=>motor;
        public FOV perception=new FOV();public IEnemyPerception fov=>perception;
        public IDamagable damageController {get;}=new Damage();
        public EnemyChaseHandler ChaseHandler {get;}=new EnemyChaseHandler(new CharacterBehaviourStatsSO());
    }
    private class ChaseState : BaseChaseState<ChaseContext> {}
    private static void CloseTargetBehind()
    {
        var ctx=new ChaseContext();var target=new Damage();target.origin.position=new Vector3(0,0,-.4f);
        ctx.perception.currentTarget=target;ctx.perception.visible=false;ctx.motor.pathDistance=.4f;
        var chase=new ChaseState();chase.Init(ctx);chase.Enter();Time.deltaTime=.01f;
        Check(chase.Run()==AIStateResult.None,"Close invisible target must wait for facing");
        Check(ctx.motor.stops==1&&ctx.motor.rotations==1,"Close target behind must stop locomotion and turn");
        ctx.perception.visible=true;Check(chase.Run()==AIStateResult.Attack,"Visible close target must enter combat");
        ctx.perception.visible=false;Time.time+=.21f;target.origin.position=new Vector3(0,0,-10);ctx.motor.pathDistance=10;
        Check(chase.Run()==AIStateResult.None&&ctx.motor.stops==1&&ctx.motor.rotations==1,"Distant target behind must retain pursuit");
        Time.time+=.21f;target.origin.position=new Vector3(0,0,-.4f);ctx.motor.pathDistance=10;
        Check(chase.Run()==AIStateResult.None&&ctx.motor.stops==1,"Long detour to nearby target must keep pursuit");
        chase.Exit();Check(!ctx.motor.IsSprinting,"Chase exit must still reset sprint");
    }
    public static int Main(){CloseTargetBehind();DefenceChance();DynamicAggression();Aggression();Human();Animal();Series();State();Idle();HumanStates();NavigationStates();Strafe();Console.WriteLine("PASS: "+checks+" AI assertions on shared states, human/animal controllers and animation lifecycle; Animator, physics and audio are test doubles.");return 0;}
}

public class CharacterBehaviourStatsSO {public float maxCantReachTimer=1,maxLostTargetTimer=1,maxChaseDistance=30,fromChaseToCombatDistance=2;public float minTimeInStrafeState=0.1f,maxTimeInStrafeState=0.1f,maxTargetDistanceInStrafe=10;public float maxWaitTimer=0.15f,minRepositionCooldown=1,maxRepositionCooldown=1,willMoveChance=0;public int minIdleStationary=1,maxIdleStationary=1;public float attackTransitionChance=1f; public float dodgeChanceMultiplier=0f; public float emitAttackRange=0f; public float initialDodgeChance=0f; public float initialPoweAttackChance=0f; public float maxCombatCooldown=2f; public float maxDistanceInCombat=5f; public int maxPunchesCount=2; public float minCombatCooldown=2f; public int minPunchesCount=2; public float powerAttackChanceMultiplier=0f; public float aggression=0f; public float targetLockOnDistance=0f;}
public enum AIStateResult { None,Idle,Patrol,Chase,Attack,Wait,MoveToStartPosition,Strafe }
public class FOV : IEnemyPerception
{
    public IDamagable currentTarget {get;set;}public bool visible=true;public int checks;
    public bool IsTargetVisible()=>visible;public void CheckTargets(){checks++;}
    public void SetLockedTarget(IDamagable t){currentTarget=t;}public void ResetLockedTarget(){currentTarget=null;}public void StartCheckCooldown(){}
}
public class EnemyStateTracker { public EnemyCombatHandler combatHandler; }
public class Navigation : IAINavigation
{
    public bool active=true,reached;public int queries;public bool IsOnNavMesh=>true; public bool HasActivePath=>active;public int AgentTypeId=>0;
    public bool TryProjectToNavMesh(Vector3 p,float d,out Vector3 result){result=p;return true;}
    public bool CanMoveDirectly(Vector3 p)=>reachable;
    public bool TryMoveTo(Vector3 p)=>true;public bool TryGetPathDistance(Vector3 p,out float d){queries++;d=1;return reachable;}
    public bool HasReachedDestination(float tolerance=0.1f)=>reached;public bool reachable=true;public bool HasCompletePath(Vector3 from,Vector3 to){queries++;return reachable;}
}
public class AnimalEnemyBrainContext : IEnemyCombatStateContext, IWaitForTargetContext, IReturnHomeContext, IStrafeStateContext
{
    public Transform self {get;}=new Transform();public AnimalMotor motor;
    public IAIMovement Motor=>motor;public IStrafeMovement movement;public IStrafeMovement CombatMovement=>movement;public IDodgeMovement DodgeMovement=>null;public IJumpState JumpState=>null;
    public IMeleeCombat combat;public IMeleeCombat Combat=>combat;public EnemyStateTracker stateTracker;
    public Vector3 permamentPosition=>Vector3.zero;public EnemyWaitForTargetHandler WaitHandler {get;set;}
    public EnemyStrafeHandler StrafeHandler {get;set;}public ICombatDefense Defense=>null;public ICharacterAudio CombatVoice=>null;
    public FOV fov=new FOV();IEnemyPerception IEnemyCombatStateContext.fov=>fov;IEnemyPerception IWaitForTargetContext.fov=>fov;IEnemyPerception IReturnHomeContext.fov=>fov;IEnemyPerception IStrafeStateContext.fov=>fov;
    public Navigation navigation=new Navigation();public IAINavigation agentController=>navigation;public EnemyCombatHandler CombatHandler=>stateTracker.combatHandler;
}
public interface IPushable {bool IsPushed {get;} }
public interface IEmitter {void StartEmit();void EndEmit();bool IsEmitting {get;} }
public class Emitter : IEmitter {public int starts,ends;public bool IsEmitting {get;set;}public void StartEmit(){starts++;IsEmitting=true;}public void EndEmit(){ends++;IsEmitting=false;}}
public class SpellInventory : ISpellInventory {public SpellData CurrentItem {get;}=new SpellData();public bool available=true;public int topups;public bool TrySelectRandomSpell()=>available;public void TopUpCurrentItem(int count){topups+=count;}}
public class CombatMotor : AnimalMotor, ICombatMovement
{
    public bool CanMoveBackward {get;set;}=true;
    public int localMoves,strafes;public Coroutine strafeCoroutine {get;set;}public bool IsDodging {get;set;}public bool IsJumping {get;set;}public bool IsTurning {get;set;}
    public bool strafing;public void SetStrafe(bool active){strafing=active;}public void StartStrafe(Transform a,Transform b){strafes++;strafeCoroutine=new Coroutine();}public void StopStrafe(){stops++;strafeCoroutine=null;}
    public void MoveLocal(Vector3 p){localMoves++;}public void Dodge(Vector2 p){IsDodging=true;}
}
public class Defense : ICombatDefense {public bool active;public int calls;public void SetDefense(bool active){this.active=active;calls++;}}
public class EnemyBrainContext : IEnemyCombatContext, IWaitForTargetContext, IReturnHomeContext
{
    public Vector3 permamentPosition=>Vector3.zero;public EnemyWaitForTargetHandler WaitHandler {get;set;}
    public Transform self {get;}=new Transform();public CombatMotor motor=new CombatMotor();public IAIMovement Motor=>motor;public IStrafeMovement CombatMovement=>motor;
    public IDodgeMovement DodgeMovement=>motor;public IJumpState JumpState=>motor;public FOV perception=new FOV();public IEnemyPerception fov=>perception;
    public Navigation navigation=new Navigation();public IAINavigation agentController=>navigation;public EnemyCombatHandler CombatHandler {get;set;}
    public IMeleeCombat Combat {get;set;}public ICombatDefense Defense {get;set;}public ICharacterAudio CombatVoice {get;}=new CharacterAudioManager();
    public IEmitter emitter {get;set;}public ISpellInventory spellInventory {get;set;}public IDamagable damageController {get;set;}=new Damage();
}

public class SpellData {public int quantity=20;}

public class EnemyStateContext : IIdleStateContext
{
    public IAIMovement Motor {get;set;}public IEnemyPerception fov {get;set;}
    public IEnemyNotifier notifierManager=>null;public ICharacterAudio audioManager=>null;
    public EnemyIdleHandler IdleHandler {get;set;}public EnemyCombatHandler CombatHandler {get;set;}
    public ISpecialActionAnimator SpecialActionAnimator {get;set;}public Vector3 permamentForward=>Vector3.zero;
}
