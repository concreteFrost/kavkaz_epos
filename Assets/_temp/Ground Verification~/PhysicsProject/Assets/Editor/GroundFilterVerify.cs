using System; using System.Collections.Generic; using System.IO; using UnityEditor; using UnityEngine;
public static class GroundFilterVerify {
 private sealed class Shield : IShield { public int durabilityCalls; public bool IsProtectionActive=>true; public ShieldData ShieldData()=>new ShieldData(); public void ReduceDurability(float n){durabilityCalls++;} }
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 public static void Run(){try{
  var owner=new GameObject("Owner"); owner.AddComponent<SphereCollider>();var attack=owner.AddComponent<GroundFilterProbe>();attack.Init();var source=new ProbeSource{origin=owner.transform};
  var targetObject=new GameObject("Target");targetObject.transform.position=Vector3.forward;targetObject.transform.forward=Vector3.back;var target=targetObject.AddComponent<ProbeTarget>();var collider=targetObject.AddComponent<BoxCollider>();target.HasGroundContact=false;var shield=new Shield();target.Protection=shield;
  var data=new DamageData{finalDamage=10};var ignore=new List<CharacterType>();
  attack.EnableCollider(data,ignore,source,AttackOrigin.ground);attack.Hit(collider);
  Check(target.hits==0 && !attack.isAttackRegistered,"Ground hit airborne target");Check(shield.durabilityCalls==0,"Airborne dodge consumed shield durability");
  target.HasGroundContact=true;attack.Hit(collider);Check(target.hits==1,"Landing during active hit was ignored");Check(shield.durabilityCalls==1,"Grounded shield path changed");attack.Hit(collider);Check(target.hits==1,"Repeated collision hit twice");
  target.HasGroundContact=false;target.Protection=null;
  attack.EnableCollider(data,ignore,source,AttackOrigin.left);attack.Hit(collider);Check(target.hits==2,"Left attack missed airborne target");
  attack.EnableCollider(data,ignore,source,AttackOrigin.right);attack.Hit(collider);Check(target.hits==3,"Right attack missed airborne target");
  attack.EnableCollider(data,ignore,source,AttackOrigin.ground);attack.DisableCollider();attack.EnableCollider(data,ignore,source);attack.Hit(collider);Check(target.hits==4,"Legacy activation retained Ground origin");
  attack.EnableCollider(data,ignore,source,AttackOrigin.ground);attack.EnableCollider(data,ignore,source,AttackOrigin.right);attack.Hit(collider);Check(target.hits==5,"Origin not refreshed on activation");
  File.WriteAllText("../ground-filter-result.txt","PASS: Ground skips airborne target before hit registration and shield handling; landing within active hit succeeds once; Left/Right and legacy activations hit airborne targets; origin resets between activations.");EditorApplication.Exit(0);
 }catch(Exception e){File.WriteAllText("../ground-filter-result.txt",e.ToString());EditorApplication.Exit(1);}}
}
