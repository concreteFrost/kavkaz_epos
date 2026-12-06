using System;
using System.Reflection;
using UnityEngine;
namespace UnityEngine {
 public class MonoBehaviour { public bool isActiveAndEnabled = true; }
 public class Transform { public IDamagable target; public T GetComponentInChildren<T>() => (T)(object)target; }
}
public interface IAttackSource { Transform Source(); }
public interface IDamagable { bool IsDead {get;} event Action<IAttackSource> DamageTaken; }
public interface IPushable { event Action<IAttackSource> PushReceived; }
public interface IEnemyPerception { IDamagable currentTarget {get;} void SetLockedTarget(IDamagable target); }
class Damage : IDamagable, IPushable {
 public bool IsDead {get;set;}
 public event Action<IAttackSource> DamageTaken;
 public event Action<IAttackSource> PushReceived;
 public int DamageCount => DamageTaken?.GetInvocationList().Length ?? 0;
 public int PushCount => PushReceived?.GetInvocationList().Length ?? 0;
 public void Hit(IAttackSource s) => DamageTaken?.Invoke(s);
 public void Push(IAttackSource s) => PushReceived?.Invoke(s);
}
class AttackSource : IAttackSource { public Transform origin; public Transform Source() => origin; }
class Perception : IEnemyPerception { public IDamagable currentTarget {get;set;} public void SetLockedTarget(IDamagable t) => currentTarget=t; }
class Probe {
 static int count;
 static void Check(bool ok,string name) { if(!ok)throw new Exception(name); count++; }
 static void Lifecycle(InterruptionManager m,string method) => typeof(InterruptionManager).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(m,null);
 static void Main() {
  var self=new Transform(); var damage=new Damage(); var fov=new Perception(); var attacker=new Damage(); var source=new AttackSource {origin=new Transform {target=attacker}};
  var m=new InterruptionManager(); Lifecycle(m,"OnEnable"); Lifecycle(m,"OnDisable"); Check(damage.DamageCount==0,"before init safe");
  m.Init(self,damage,null,fov); Check(damage.DamageCount==1,"optional push");
  damage.Hit(source); Check(fov.currentTarget==attacker,"unseen attacker acquired without visibility query");
  var existing=new Damage(); fov.currentTarget=existing; damage.Hit(source); Check(fov.currentTarget==existing,"existing target preserved");
  fov.currentTarget=null; damage.Hit(null); Check(fov.currentTarget==null,"environment damage");
  damage.Hit(new AttackSource()); Check(fov.currentTarget==null,"missing transform");
  damage.Hit(new AttackSource {origin=new Transform()}); Check(fov.currentTarget==null,"missing damageable");
  damage.Hit(new AttackSource {origin=self}); Check(fov.currentTarget==null,"self transform");
  damage.Hit(new AttackSource {origin=new Transform {target=damage}}); Check(fov.currentTarget==null,"self damageable");
  attacker.IsDead=true; damage.Hit(source); Check(fov.currentTarget==null,"dead attacker"); attacker.IsDead=false;
  damage.IsDead=true; damage.Hit(source); Check(fov.currentTarget==null,"dead victim"); damage.IsDead=false;
  m.Init(self,damage,damage,fov); Check(damage.DamageCount==1 && damage.PushCount==1,"reinit no duplicate");
  damage.Push(source); Check(fov.currentTarget==attacker,"human push retained"); fov.currentTarget=null;
  m.isActiveAndEnabled=false; Lifecycle(m,"OnDisable"); Check(damage.DamageCount==0 && damage.PushCount==0,"disable unsubscribes both");
  damage.Hit(source); Check(fov.currentTarget==null,"disabled no reaction");
  m.isActiveAndEnabled=true; Lifecycle(m,"OnEnable"); Lifecycle(m,"OnEnable"); Check(damage.DamageCount==1 && damage.PushCount==1,"enable once");
  damage.Hit(source); Check(fov.currentTarget==attacker,"reactivation restores reaction");
  var other=new Damage(); m.Init(self,other,null,fov); Check(damage.DamageCount==0 && damage.PushCount==0 && other.DamageCount==1,"rebind removes old events");
  m.isActiveAndEnabled=false; Lifecycle(m,"OnDisable"); m.Init(self,damage,null,fov); Check(damage.DamageCount==0,"init disabled");
  m.isActiveAndEnabled=true; Lifecycle(m,"OnEnable"); Check(damage.DamageCount==1,"enable after disabled init");
  Console.WriteLine($"PASS: {count} damage reaction assertions");
 }
}
