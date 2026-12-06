using System;
using System.Reflection;
using UnityEngine;

// Проверяется логика исходных состояний и мозгов; Unity и навигация заменены тестовыми зависимостями.
namespace UnityEngine
{
    public class MonoBehaviour
    {
        public Transform transform = new Transform();
        public bool isActiveAndEnabled = true;
        public void StopAllCoroutines() { }
        public static T FindAnyObjectByType<T>() where T : class => null;
    }
    public class SerializeField : Attribute { }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class MinAttribute : Attribute { public MinAttribute(float v) { } }
    public class Animator { }
    public class Transform { public Vector3 position; public Vector3 forward = new Vector3(0, 0, 1); }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x=x; this.y=y; } public static Vector2 operator *(Vector2 a,float b) => new Vector2(a.x*b,a.y*b); }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z) { this.x=x;this.y=y;this.z=z; }
        public float sqrMagnitude => x*x+y*y+z*z;
        public static Vector3 operator +(Vector3 a,Vector3 b) => new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static float Distance(Vector3 a,Vector3 b) => (float)Math.Sqrt((a-b).sqrMagnitude);
    }
    public static class Time { public static float time; public static float deltaTime; }
    public static class Random { public static float Range(float a,float b) => a; public static Vector2 insideUnitCircle => new Vector2(1,0); }
    public static class Debug { public static void LogError(string s,object o) => throw new Exception(s); }
}
namespace Unity.VisualScripting.Antlr3.Runtime.Misc { }
public interface IDamagable { bool IsDead { get; } bool IsDamaged { get; } bool IsKnockedOut { get; } }
public class Damage : IDamagable { public bool IsDead { get;set; } public bool IsDamaged { get;set; } public bool IsKnockedOut { get;set; } }
public class AgentController
{
    public bool IsOnNavMesh=true, HasActivePath, reached, canProject=true, canMove=true;
    public int pathRequests;
    public bool TryProjectToNavMesh(Vector3 target,float distance,out Vector3 position) { position=target;return canProject; }
    public bool HasReachedDestination() => reached;
}
public class TestMotor : MonoBehaviour, IAIMovement
{
    public bool StopMove { get;set; } public bool BlockRotation { get;set; } public bool IsSprinting { get;set; }
    public AgentController agent; public Vector3 destination; public int stops, unlocks, directMoves;
    public void MoveCharacter(Vector3 destination) { directMoves++;this.destination=destination; }
    public bool TryMoveTo(Vector3 destination) { agent.pathRequests++;this.destination=destination;agent.HasActivePath=agent.canMove;return agent.canMove; }
    public void StopMovement() { stops++;agent.HasActivePath=false; }
    public bool TryMoveTo(Vector3 destination,out float distance) { distance=0;return TryMoveTo(destination); }
    public void SetLockTarget(Transform target) { }
    public void ResetLockTarget() { unlocks++; }
    public void ResetSprint() { IsSprinting=false; }
    public void RotateToDirection(Vector3 d) { }
    public void RotateToTarget(Vector3 p) { }
}
public class HumanoidAIMotor : TestMotor { public bool IsJumping; }
public class AnimalMotor : TestMotor { }
public class EnemyFOVController { public IDamagable currentTarget, discovered; public void ResetLockedTarget() { currentTarget=null; } public void CheckTargets() { if(discovered!=null) currentTarget=discovered; } }
public class EnemyNotifierManager { public int notifications; public void Notify(IDamagable target) { notifications++; } }
public class CharacterAudioManager { public int alerts; public void PlayAlert() { alerts++; } }
public class CharacterBehaviourStatsSO { public float minIdleStationary=1,maxIdleStationary=1,maxDestiantionRadius=2; public int maxPatrolAttempts=3; }
public class EnemyCombatHandler { public int resets; public void ResetCombatState() { resets++; } }
public class EnemyStateTracker
{
    public EnemyIdleHandler idleHandler;
    public EnemyPatrolHandler patrolHandler;
    public EnemyCombatHandler combatHandler=new EnemyCombatHandler();
    public EnemyStateTracker(CharacterBehaviourStatsSO stats) { idleHandler=new EnemyIdleHandler(stats);patrolHandler=new EnemyPatrolHandler(stats); }
}
public class HumanoidAIController { } public class CharacterStatsController { } public interface IRagdollController { }
public interface IHumanoidMeleeCombat { } public class HumanoidWeaponSetter { } public class CharacterEmitter { }
public class CharacterSpellInventory { } public class BaseCharacterInteractor { } public class AnimalAnimatorController { }
public class PlayerServiceLocator : MonoBehaviour { }
public class PlayerData { public PlayerServiceLocator serviceLocator; }
public class GameRunner { public static GameRunner Instance; public PlayerData Player; }
public class TypedState<T> : AIState<T>
{
    public int entered,exited,runs; public AIStateResult result;
    public override void Enter() { entered++; }
    public override void Exit() { exited++; }
    public override AIStateResult Run() { runs++;return result; }
}
public static class Regression
{
    private static int checks;
    private static void Check(bool result,string message) { if(!result)throw new Exception(message);checks++; }
    private static void Set(object obj,string name,object value)
    {
        for(Type t=obj.GetType();t!=null;t=t.BaseType)
        {
            FieldInfo field=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            if(field!=null) { field.SetValue(obj,value);return; }
        }
        throw new Exception("Missing field: "+name);
    }
    private static void Tick(object brain)
    {
        for(Type t=brain.GetType();t!=null;t=t.BaseType)
        {
            MethodInfo method=t.GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            if(method!=null) { method.Invoke(brain,null);return; }
        }
        throw new Exception("Missing Update");
    }
    private static EnemyStateContext Context(bool animal)
    {
        var agent=new AgentController();var fov=new EnemyFOVController();var tracker=new EnemyStateTracker(new CharacterBehaviourStatsSO());
        if(animal)
        {
            var motor=new AnimalMotor {agent=agent};motor.transform.position=new Vector3(10,0,0);
            return new AnimalEnemyBrainContext(motor,new Vector3(1,0,0),null,null,fov,agent,null,tracker);
        }
        var humanMotor=new HumanoidAIMotor {agent=agent};humanMotor.transform.position=new Vector3(10,0,0);
        return new EnemyBrainContext {motor=humanMotor,self=humanMotor.transform,permamentPosition=new Vector3(1,0,0),fov=fov,agentController=agent,stateTracker=tracker,notifierManager=new EnemyNotifierManager(),audioManager=new CharacterAudioManager(),damageController=new Damage()};
    }
    private static void States(bool animal)
    {
        EnemyStateContext ctx=Context(animal);var motor=(TestMotor)ctx.Motor;
        var idle=new EnemyIdleState();idle.Init(ctx);ctx.Motor.IsSprinting=true;idle.Enter();
        Check(motor.stops==1&&!motor.IsSprinting&&motor.unlocks==1,"Idle must reset movement for either motor");
        Check(ctx.stateTracker.combatHandler.resets==1,"Idle must preserve combat reset");
        Time.deltaTime=0.4f;Check(idle.Run()==AIStateResult.None,"Idle timer too early");
        Time.deltaTime=0.7f;Check(idle.Run()==AIStateResult.Patrol,"Idle must request Patrol");
        idle.Exit();idle.Enter();Time.deltaTime=0;Check(idle.Run()==AIStateResult.None,"Idle timer must restart");
        ctx.fov.currentTarget=new Damage();Check(idle.Run()==AIStateResult.Chase,"Idle must request Chase");
        if(!animal)Check(ctx.notifierManager.notifications==1&&ctx.audioManager.alerts==1,"Human target notification changed");
        ctx.fov.currentTarget=null;
        var patrol=new EnemyPatrolState();patrol.Init(ctx);Set(patrol,"patrolFromHome",animal);Set(patrol,"maxWalkTime",animal?15f:0f);
        Time.time=0;patrol.Enter();Check(motor.destination.x==(animal?3f:12f),"Patrol origin policy changed");
        Check(patrol.Run()==AIStateResult.None,"Active route must continue");
        int requests=ctx.agentController.pathRequests;for(int i=0;i<20;i++)patrol.Run();
        Check(ctx.agentController.pathRequests==requests&&motor.directMoves==0,"Patrol must not recalculate route each frame");
        Time.time=20;Check(patrol.Run()==(animal?AIStateResult.Idle:AIStateResult.None),"Patrol time limit policy changed");
        ctx.agentController.reached=true;Check(patrol.Run()==AIStateResult.Idle,"Arrival must end Patrol");
        patrol.Exit();Check(!ctx.agentController.HasActivePath,"Patrol exit must stop route");
        ctx.agentController.reached=false;ctx.agentController.canProject=false;patrol.Enter();
        Check(patrol.Run()==AIStateResult.Idle,"Failed path must return Idle");patrol.Exit();
        ctx.agentController.canProject=true;ctx.agentController.IsOnNavMesh=false;patrol.Enter();
        Check(patrol.Run()==AIStateResult.Idle,"Disabled agent must not patrol");patrol.Exit();
        ctx.agentController.IsOnNavMesh=true;ctx.agentController.canMove=false;patrol.Enter();
        Check(patrol.Run()==AIStateResult.Idle,"Rejected route must return Idle");patrol.Exit();
    }
    private static void Brains()
    {
        foreach(bool animal in new[]{false,true})
        {
            EnemyStateContext ctx=Context(animal);var idle=new EnemyIdleState();var patrol=new EnemyPatrolState();
            AIBrain brain;
            if(animal)
            {
                var enemy=new AnimalEnemyBrain();brain=enemy;Set(enemy,"idle",idle);Set(enemy,"patrol",patrol);
                var chase=new TypedState<EnemyStateContext>();Set(enemy,"chase",chase);
                enemy.Init((AnimalEnemyBrainContext)ctx,new Damage());
            }
            else
            {
                var enemy=new EnemyBrain();brain=enemy;Set(enemy,"idle",idle);Set(enemy,"patrol",patrol);
                Set(enemy,"chase",new TypedState<EnemyStateContext>());
                foreach(string slot in new[]{"attack","strafe","wait","moveToStart"})Set(enemy,slot,new TypedState<EnemyBrainContext>());
                enemy.Init((EnemyBrainContext)ctx);enemy.SetActivated(true);
            }
            Time.deltaTime=2;Tick(brain);Check(ctx.agentController.HasActivePath,"Both brains must enter shared Patrol");
            if(!animal)Check(((EnemyBrain)brain).currentState==patrol,"Current state Inspector reference must include shared states");
            brain.SetPaused(true);Check(!ctx.agentController.HasActivePath,"Pause must stop Patrol");
            int requests=ctx.agentController.pathRequests;Tick(brain);Check(requests==ctx.agentController.pathRequests,"Paused brain must not run states");
            brain.SetPaused(false);Time.deltaTime=0;Tick(brain);Check(!ctx.agentController.HasActivePath,"Resume must restart Idle");
            ctx.fov.currentTarget=new Damage();Tick(brain);brain.ForceStop();Check(!ctx.agentController.HasActivePath,"Stopping combat transition must leave no route");
        }
        var friendly=new AnimalFriendlyBrain();var friendlyIdle=new TypedState<AnimalFriendlyBrainContext>();var friendlyPatrol=new TypedState<AnimalFriendlyBrainContext>();
        Set(friendly,"idle",friendlyIdle);Set(friendly,"patrol",friendlyPatrol);friendly.Init(new AnimalFriendlyBrainContext(null,new Vector3(),null,null,null));
        Check(friendlyIdle.entered==1,"Friendly animal Idle must still initialize");
        friendlyIdle.result=AIStateResult.Patrol;Tick(friendly);Check(friendlyPatrol.entered==1,"Friendly animal Patrol must still initialize");
        friendly.SetPaused(true);Check(friendlyPatrol.exited==1,"Friendly pause must exit Patrol");
        friendly.SetPaused(false);Check(friendlyIdle.entered==2,"Friendly resume must enter Idle");
    }
    public static int Main()
    {
        States(false);States(true);Brains();Console.WriteLine("PASS: "+checks+" assertions; shared states, both enemy brains, and friendly animal lifecycle. Unity dependencies are test doubles.");return 0;
    }
}
