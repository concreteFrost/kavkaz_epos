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
    public static class Mathf { public static float Max(float a,float b) => Math.Max(a,b); }
    public static class Time { public static float time; public static float deltaTime; }
    public static class Random { public static float value => 0f; public static int Range(int a,int b) => a; public static float Range(float a,float b) => a; public static Vector2 insideUnitCircle => new Vector2(1,0); }
    public static class Debug { public static void LogError(string s,object o) => throw new Exception(s); }
}
namespace Unity.VisualScripting.Antlr3.Runtime.Misc { }
public interface IDamagable { bool IsDead { get; } bool IsDamaged { get; } bool IsKnockedOut { get; } Transform GetOrigin(); Transform GetAimTransform(); }
public interface IAttackSource { }
public class Damage : IDamagable { public Transform origin=new Transform(); public Transform GetOrigin()=>origin; public Transform GetAimTransform()=>origin; public bool IsDead { get;set; } public bool IsDamaged { get;set; } public bool IsKnockedOut { get;set; } }
public class AgentController
{
    public bool IsOnNavMesh=true, HasActivePath, reached, canProject=true, canMove=true;
    public int pathRequests, distanceQueries; public float reportedPathDistance=10;
    public bool TryGetPathDistance(Vector3 dest,out float distance) { distanceQueries++;distance=reportedPathDistance;return IsOnNavMesh&&canMove; }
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
    public bool TryMoveTo(Vector3 destination,out float distance) { distance=agent.reportedPathDistance;return TryMoveTo(destination); }
    public Transform lockedTarget;
    public void SetLockTarget(Transform target) { lockedTarget=target; }
    public void ResetLockTarget() { unlocks++;lockedTarget=null; }
    public void ResetSprint() { IsSprinting=false; }
    public void RotateToDirection(Vector3 d) { }
    public void RotateToTarget(Vector3 p) { }
}
public class HumanoidAIMotor : TestMotor { public bool IsJumping; }
public class AnimalMotor : TestMotor { }
public class EnemyFOVController { public bool visible=true; public bool IsTargetVisible()=>visible; public void StartCheckCooldown() { } public IDamagable currentTarget, discovered; public void ResetLockedTarget() { currentTarget=null; } public void CheckTargets() { if(discovered!=null) currentTarget=discovered; } }
public class EnemyNotifierManager { public int notifications; public void Notify(IDamagable target) { notifications++; } }
public class CharacterAudioManager { public int alerts; public void PlayAlert() { alerts++; } }
public class CharacterBehaviourStatsSO { public float minIdleStationary=1,maxIdleStationary=1,maxDestiantionRadius=2; public int maxPatrolAttempts=3; public float maxCantReachTimer=1,maxLostTargetTimer=0.5f,maxChaseDistance=30,fromChaseToCombatDistance=2,maxWaitTimer=0.5f,minRepositionCooldown=1,maxRepositionCooldown=1,willMoveChance; }
public class EnemyCombatHandler { public int resets; public void ResetCombatState() { resets++; } }
public class EnemyStateTracker
{
    public EnemyIdleHandler idleHandler;
    public EnemyPatrolHandler patrolHandler;
    public EnemyChaseHandler chaseHandler; public EnemyWaitForTargetHandler waitForTargetHandler;
    public EnemyCombatHandler combatHandler=new EnemyCombatHandler();
    public EnemyStateTracker(CharacterBehaviourStatsSO stats) { chaseHandler=new EnemyChaseHandler(stats);waitForTargetHandler=new EnemyWaitForTargetHandler(stats); idleHandler=new EnemyIdleHandler(stats);patrolHandler=new EnemyPatrolHandler(stats); }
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
    private static void Chase(bool animal)
    {
        var ctx=Context(animal);var motor=(TestMotor)ctx.Motor;var target=new Damage();target.origin.position=new Vector3(20,0,0);ctx.fov.currentTarget=target;
        var chase=new EnemyChaseState();chase.Init(ctx);Time.time=0;Time.deltaTime=0;chase.Enter();
        Check(chase.Run()==AIStateResult.None && ctx.agentController.pathRequests==1 && motor.IsSprinting,"Chase must start a route for either motor");
        target.origin.position=new Vector3(22,0,0);Time.time=0.1f;chase.Run();Check(ctx.agentController.pathRequests==1,"Chase must throttle path updates");
        Time.time=0.2f;chase.Run();Check(ctx.agentController.pathRequests==2 && motor.destination.x==22,"Chase must follow a moving target");
        var other=new Damage();other.origin.position=new Vector3(21,0,0);ctx.fov.currentTarget=other;chase.Run();Check(ctx.agentController.pathRequests==3,"A changed target must update immediately");
        ctx.agentController.reportedPathDistance=40;Time.time=1;Check(chase.Run()==AIStateResult.MoveToStartPosition,"Long route must request return home");chase.Exit();
        Check(!motor.IsSprinting && !ctx.agentController.HasActivePath,"Chase exit must stop route and sprint");
        other.origin.position=new Vector3(11.5f,0,0);ctx.agentController.reportedPathDistance=1.5f;chase.Enter();Check(chase.Run()==AIStateResult.Attack,"Visible target in range must request combat");
        ctx.fov.visible=false;Time.deltaTime=0;Check(chase.Run()==AIStateResult.None,"Invisible close target must not enter combat");chase.Exit();
        ctx.fov.visible=true;ctx.agentController.canMove=false;chase.Enter();Check(chase.Run()==AIStateResult.Wait,"No complete route must request Wait");chase.Exit();
        ctx.agentController.canMove=true;ctx.damageController=new Damage{IsKnockedOut=true};chase.Enter();int requests=ctx.agentController.pathRequests;
        Check(chase.Run()==AIStateResult.None && ctx.agentController.pathRequests==requests && !ctx.agentController.HasActivePath,"Knockout must suppress route requests without ragdoll dependency");
        ((Damage)ctx.damageController).IsKnockedOut=false;chase.Run();Check(ctx.agentController.pathRequests==requests+1,"Recovery must refresh route immediately");
        ctx.fov.currentTarget=null;Check(chase.Run()==AIStateResult.Idle,"Missing target must return Idle");ctx.fov.currentTarget=other;other.IsDead=true;Check(chase.Run()==AIStateResult.Idle,"Dead target must return Idle");
        other.IsDead=false;ctx.fov.visible=false;Time.deltaTime=0.2f;chase.Enter();chase.Run();chase.Run();Check(chase.Run()==AIStateResult.Patrol,"Lost target timeout must request Patrol");chase.Exit();
    }
    private static IAIState Current(AnimalEnemyBrain brain)
    {
        var field=typeof(BaseAnimalBrain<AnimalEnemyBrainContext>).GetField("stateMachine",BindingFlags.Instance|BindingFlags.NonPublic);
        return ((AIStateMachine)field.GetValue(brain)).CurrentState;
    }
    private static void WolfTransitions()
    {
        var ctx=(AnimalEnemyBrainContext)Context(true);var brain=new AnimalEnemyBrain();var motor=ctx.motor;
        var idle=new EnemyIdleState();var patrol=new EnemyPatrolState();var chase=new EnemyChaseState();var combat=new AnimalEnemyCombatState();var wait=new AnimalEnemyWaitForTargetState();var home=new AnimalEnemyRunawayState();
        Set(brain,"idle",idle);Set(brain,"patrol",patrol);Set(brain,"chase",chase);Set(brain,"attack",combat);Set(brain,"waitForTarget",wait);Set(brain,"runaway",home);
        brain.Init(ctx,new Damage());var target=new Damage();target.origin.position=new Vector3(20,0,0);ctx.fov.currentTarget=target;Time.deltaTime=0;Time.time=0;
        Tick(brain);Check(Current(brain)==chase,"Wolf must leave Idle for the shared Chase");Tick(brain);Check(motor.destination.x==20 && ctx.agentController.HasActivePath,"Wolf must move towards target");
        Time.time=0.2f;target.origin.position=new Vector3(11.5f,0,0);ctx.agentController.reportedPathDistance=1.5f;Tick(brain);Check(Current(brain)==combat && !ctx.agentController.HasActivePath && motor.lockedTarget==target.origin,"Wolf must stop and face target in combat range");
        target.origin.position=new Vector3(25,0,0);Tick(brain);Check(Current(brain)==chase,"Target leaving range must restart Chase");ctx.agentController.reportedPathDistance=15;Tick(brain);Check(motor.destination.x==25,"Repeated chase must update destination");
        ctx.agentController.canMove=false;Time.time=0.5f;Tick(brain);Check(Current(brain)==wait && !ctx.agentController.HasActivePath,"Blocked path must enter Wait");
        ctx.agentController.canMove=true;Tick(brain);Check(Current(brain)==chase,"Recovered path must exit Wait into Chase");
        ctx.agentController.canMove=false;Tick(brain);Time.deltaTime=0.2f;for(int i=0;i<3;i++){ Time.time+=0.2f;Tick(brain); }
        Check(Current(brain)==home,"Wait timeout must request return home");
        ctx.agentController.canMove=true;brain.ForceChangeState(chase);ctx.fov.currentTarget=target;ctx.agentController.reportedPathDistance=40;Time.deltaTime=0;Tick(brain);Check(Current(brain)==home,"Long chase must return home");
        Check(motor.destination.x==ctx.permamentPosition.x && ctx.fov.currentTarget==null,"Return home must clear target and use spawn position");
        ctx.agentController.reached=true;Tick(brain);Check(Current(brain)==idle,"Home arrival must restore Idle");
    }
    public static int Main()
    {
        States(false);States(true);Brains();Chase(false);Chase(true);WolfTransitions();Console.WriteLine("PASS: "+checks+" assertions; shared Idle/Patrol/Chase, human and animal contexts, repeated wolf pursuit, blocked path recovery, return home, pause, and friendly animals. Unity dependencies are test doubles.");return 0;
    }
}
