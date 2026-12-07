using System;using System.Reflection;using UnityEngine;
namespace UnityEngine {
 public class MonoBehaviour {public Transform transform=new Transform();}
 public class SerializeField:Attribute{} public class HeaderAttribute:Attribute{public HeaderAttribute(string s){}} public class TooltipAttribute:Attribute{public TooltipAttribute(string s){}} public class MinAttribute:Attribute{public MinAttribute(float f){}}
 public class StateMachineBehaviour {public virtual void OnStateEnter(Animator a,AnimatorStateInfo s,int l){}public virtual void OnStateExit(Animator a,AnimatorStateInfo s,int l){}public virtual void OnStateUpdate(Animator a,AnimatorStateInfo s,int l){}}
 public struct AnimatorStateInfo{}
 public class Animator {public object motor,special;public Vector3 deltaPosition;public T GetComponent<T>()=>(T)motor;public T GetComponentInChildren<T>()=>(T)special;}
 public struct Vector3 {public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public float sqrMagnitude=>x*x+y*y+z*z;public Vector3 normalized=>this;public static Vector3 up=>new Vector3(0,1,0);public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);}
 public struct Quaternion{public static Quaternion Euler(float a,float b,float c)=>throw new Exception("Rotation is outside this fixture");}
 public class Transform{public Vector3 position,eulerAngles;public Vector3 right=new Vector3(1,0,0);public Quaternion rotation;}
 public static class Time {public static float deltaTime=0.02f;}
 public static class Mathf {public const float Rad2Deg=57.29578f;public static float Clamp01(float v)=>Math.Clamp(v,0,1);public static float InverseLerp(float a,float b,float v)=>(v-a)/(b-a);public static float Lerp(float a,float b,float t)=>a+(b-a)*t;public static float Abs(float f)=>Math.Abs(f);public static float Sign(float f)=>Math.Sign(f);public static float Atan2(float a,float b)=>(float)Math.Atan2(a,b);public static float SmoothDampAngle(float a,float b,ref float v,float s,float m,float dt)=>throw new Exception("Rotation is outside this fixture");}
}
public class AgentController{public bool IsOnNavMesh=true,stopped,hasPath;public int stops,moves;public float MoveSpeed=2,Speed;public Vector3 Velocity;public void SetStopped(bool b){stopped=b;}public void SetSpeed(float f){MoveSpeed=f;}public void StopAgent(){hasPath=false;stops++;}public void SendAgentToPosition(Vector3 p){hasPath=true;}public bool TryMoveTo(Vector3 p){hasPath=true;return true;}public bool TryMoveTo(Vector3 p,out float distance){distance=5;return TryMoveTo(p);}public void MoveAgentToPosition(Vector3 p){moves++;}}
public class Speeds{public float WalkSpeed=2,RunSpeed=7,StrafeSpeed=2;}public class CharacterStatsController{public Speeds Speed=new Speeds();}
public interface IDamagable{bool IsDead{get;}bool IsDamaged{get;}bool IsKnockedOut{get;}}
public class Damage:IDamagable{public bool IsDead{get;set;}public bool IsDamaged{get;set;}public bool IsKnockedOut{get;set;}}
public static class AnimatorParameters{public const float walkSpeed=.5f,runningSpeed=1;}
public class Special:ISpecialActionAnimator{public bool IsSpecialActionInProgress{get;set;}public bool TryPlaySpecialAction()=>true;}
class Probe{
 static int count;static void Check(bool b,string s){if(!b)throw new Exception(s);count++;}
 static void Call(AnimalMotor m,string method)=>typeof(AnimalMotor).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(m,null);
 static void Main(){
  var special=new Special();var agent=new AgentController{hasPath=true};var damage=new Damage();var motor=new AnimalMotor();motor.Init(agent,new CharacterStatsController(),damage);
  var animator=new Animator{motor=motor,special=special,deltaPosition=new Vector3(0,0,1)};var behaviour=new AnimalSpecialActionBehaviour();
  behaviour.OnStateEnter(animator,new AnimatorStateInfo(),0);Check(special.IsSpecialActionInProgress&&motor.StopMove,"entry sets flag and StopMove");Check(!agent.hasPath&&agent.stops==1,"entry clears previous route");
  motor.StopMove=false;behaviour.OnStateUpdate(animator,new AnimatorStateInfo(),0);Check(motor.StopMove,"active special restores StopMove after another state exits");
  int initialStops=agent.stops;behaviour.OnStateUpdate(animator,new AnimatorStateInfo(),0);Check(motor.StopMove&&agent.stops==initialStops,"held lock does not reset navigation every frame");
  Call(motor,"Update");Check(agent.stopped,"StopMove blocks navigation");motor.TryMoveTo(new Vector3(10,0,0));Call(motor,"Update");Check(agent.stopped&&agent.hasPath,"chase cannot resume movement during special action");
  int before=agent.moves;motor.SetStrafe(true);motor.MoveLocal(new Vector3(1,0,0));Check(agent.moves==before&&motor.StrafeInput==0,"StopMove blocks strafe");
  behaviour.OnStateExit(animator,new AnimatorStateInfo(),0);Call(motor,"Update");Check(!motor.StopMove&&!special.IsSpecialActionInProgress&&!agent.stopped,"animation exit releases StopMove and special flag");
  behaviour.OnStateEnter(animator,new AnimatorStateInfo(),0);damage.IsDamaged=true;behaviour.OnStateExit(animator,new AnimatorStateInfo(),0);Call(motor,"Update");Check(!motor.StopMove&&agent.stopped,"damage remains blocking after exit");damage.IsDamaged=false;
  motor.StopMove=true;motor.SetAttackMotion(animator,true);Call(motor,"OnAnimatorMove");Check(agent.moves==before+1,"attack root motion still works with StopMove");motor.SetAttackMotion(null,false);motor.StopMove=false;
  behaviour.OnStateEnter(animator,new AnimatorStateInfo(),0);behaviour.OnStateExit(animator,new AnimatorStateInfo(),0);Call(motor,"Update");Check(!agent.stopped,"repeated special action releases movement");
  Console.WriteLine($"PASS: {count} special action lifecycle checks; Unity/navigation test doubles; no Play Mode.");
 }
}
