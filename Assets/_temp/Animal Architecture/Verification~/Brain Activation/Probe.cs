using System;
using System.Reflection;
using UnityEngine;
namespace UnityEngine {
public class Transform {public Vector3 position;}
public struct Vector3 {public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}public static float Distance(Vector3 a,Vector3 b)=>(float)Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)+(a.z-b.z)*(a.z-b.z));}
public class MonoBehaviour {public Transform transform=new Transform();public bool isActiveAndEnabled=true;public static object found;public static T FindAnyObjectByType<T>() where T:class=>found as T;}
public static class Debug {public static void LogError(string s,object o)=>throw new Exception(s);}
}
public class PlayerServiceLocator:MonoBehaviour {}
public class PlayerData {public PlayerServiceLocator serviceLocator;}
public class GameRunner {public static GameRunner Instance;public PlayerData Player;}
public interface IDamagable {bool IsDead {get;}bool IsDamaged {get;}bool IsKnockedOut {get;}}
public class Damage:IDamagable {public bool IsDead {get;set;}public bool IsDamaged {get;set;}public bool IsKnockedOut {get;set;}}
public interface IAIState {void Enter();void Exit();void ForceExit();void Run();}
public class State:IAIState {public int entered,exited,runs;public void Enter(){entered++;}public void Exit(){exited++;}public void ForceExit(){Exit();}public void Run(){runs++;}}
public class Context:BaseAIContext {}
public class Brain:BaseAnimalBrain<Context> {public State idle=new State();public IAIState Current=>stateMachine.CurrentState;protected override IAIState IdleState()=>idle;protected override void RunStates(){stateMachine.Run();}public void Tick()=>typeof(BaseAnimalBrain<Context>).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(this,null);public void Enable()=>typeof(BaseAnimalBrain<Context>).GetMethod("OnEnable",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(this,null);public void Disable()=>typeof(BaseAnimalBrain<Context>).GetMethod("OnDisable",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(this,null);}
public static class Probe {
static int checks;static void Check(bool c,string m){if(!c)throw new Exception(m);checks++;}
public static int Main(){
var player=new PlayerServiceLocator();MonoBehaviour.found=player;player.transform.position=new Vector3(40,0,0);
var ctx=new Context{self=new Transform()};var damage=new Damage();var b=new Brain();b.Init(ctx,damage);
Check(!b.isActivated&&b.Current==null&&b.idle.entered==0,"Init must wait for activation");b.Enable();b.Tick();Check(!b.isActivated&&b.idle.runs==0,"Far player must not run or enter states");
player.transform.position=new Vector3(30,0,0);b.Tick();Check(!b.isActivated,"Activation threshold must match EnemyBrain");
player.transform.position=new Vector3(29,0,0);b.Tick();Check(b.isActivated&&b.Current==b.idle&&b.idle.entered==1&&b.idle.runs==0,"Near player activates Idle once; Run starts next frame");b.Tick();Check(b.idle.runs==1,"Activated state must run");
player.transform.position=new Vector3(100,0,0);b.Tick();Check(b.isActivated&&b.idle.runs==2,"Like enemies, active animals stay active when player leaves");
b.SetPaused(true);Check(b.Current==null&&b.isActivated,"Pause must stop state without resetting activation");b.Tick();Check(b.idle.runs==2,"Pause prevents Run");b.SetPaused(false);Check(b.Current==b.idle&&b.idle.entered==2,"Resume must restore active brain");
b.ForceStop();Check(!b.isActivated&&b.Current==null,"ForceStop clears activation like EnemyBrain");b.Tick();Check(!b.isActivated,"Far player must not reactivate stopped brain");
b.SetPaused(true);b.SetPaused(false);Check(b.Current==null,"Resuming inactive brain must not start behaviour");
player.transform.position=new Vector3(1,0,0);b.Tick();b.Disable();Check(!b.isActivated&&b.Current==null,"Disable must stop and reset activation");b.Enable();Check(b.Current==null,"Enable must wait for distance check");b.Tick();Check(b.isActivated&&b.Current==b.idle,"Enabled brain must reactivate near player");
damage.IsDamaged=true;int runs=b.idle.runs;b.Tick();Check(b.idle.runs==runs,"Damage must still suppress state execution");damage.IsDamaged=false;damage.IsDead=true;b.ForceStop();b.Tick();Check(!b.isActivated&&b.Current==null,"Dead brain must not reactivate");
MonoBehaviour.found=null;GameRunner.Instance=null;var late=new Brain();late.Init(ctx);late.Tick();Check(!late.isActivated,"Missing player must be safe");GameRunner.Instance=new GameRunner{Player=new PlayerData{serviceLocator=player}};late.Tick();Check(late.isActivated,"Shared GameRunner fallback must handle late player");
b.Init(ctx);Check(!b.isActivated&&b.Current==null,"Reinitialization resets state and activation");
Console.WriteLine("PASS: "+checks+" activation checks on production AIBrain, BaseAnimalBrain and BaseAIContext; Unity dependencies are test doubles. No Play Mode.");return 0;}
}
