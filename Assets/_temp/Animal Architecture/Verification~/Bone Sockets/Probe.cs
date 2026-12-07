using System;using System.Collections.Generic;using System.Reflection;using UnityEngine;
namespace UnityEngine {
 public class MonoBehaviour {}
 public class SerializeField:Attribute {}
 public class TooltipAttribute:Attribute {public TooltipAttribute(string s){} }
 public struct Vector3 {public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;} }
 public class Transform {public Transform parent;public Vector3 localPosition,localEulerAngles;public int reparents;public void SetParent(Transform p){parent=p;reparents++;} }
 public enum HumanBodyBones {RightHand,LeftHand,Head,Chest}
 public class Animator {public Dictionary<HumanBodyBones,Transform> bones=new Dictionary<HumanBodyBones,Transform>();public Transform GetBoneTransform(HumanBodyBones b)=>bones.TryGetValue(b,out var t)?t:null;}
}
class Probe {
 static int count;
 static void Check(bool b,string n){if(!b)throw new Exception(n);count++;}
 static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(obj,value);
 static void Main(){
  var human=new CharacterBoneSocket();var animator=new Animator();var hand=new Transform();var head=new Transform();animator.bones[HumanBodyBones.RightHand]=hand;animator.bones[HumanBodyBones.Head]=head;
  var fields=new[]{"weaponSocket","shieldSocket","rightMeleeSocket","leftMeleeSocket","spellCastSocket","eyesSocket"};
  foreach(var f in fields){var socket=new BoneSocket{socketTransform=new Transform(),bone=f=="eyesSocket"?HumanBodyBones.Head:HumanBodyBones.RightHand,localPosition=new Vector3(1,2,3),localRotation=new Vector3(4,5,6)};Set(human,f,socket);}
  human.Init(animator);
  Check(human.GetWeaponHolder.parent==hand,"human weapon bone preserved");Check(human.GetShieldHolder.parent==hand,"human shield socket retained");Check(human.GetRightMeleeSocket.parent==hand&&human.GetLeftMeleeSocket.parent==hand,"human melee pair retained");Check(human.GetSpellCastSocket.parent==hand,"human emitter retained");Check(human.GetEyesSocket.parent==head,"human eyes bone retained");Check(human.GetWeaponHolder.localPosition.y==2&&human.GetWeaponHolder.localEulerAngles.z==6,"human offsets retained");
  Set(human,"weaponSocket",new BoneSocket{socketTransform=new Transform(),bone=HumanBodyBones.Chest});human.Init(animator);Check(human.GetWeaponHolder.parent==null,"missing humanoid bone safe");Set(human,"weaponSocket",null);human.Init(animator);Check(true,"optional null human binding safe");
  var animal=new AnimalBoneSocket();var eyes=new Transform();var jaw=new Transform();var leg=new Transform();var legBone=new Transform();var absent=new Transform();
  Set(animal,"eyesSocket",new AnimalSocket{socketTransform=eyes,bone=head,localPosition=new Vector3(7,8,9)});
  Set(animal,"sockets",new AnimalSocket[]{new AnimalSocket{socketTransform=jaw,bone=head,localPosition=new Vector3(1,2,3),localRotation=new Vector3(4,5,6)},new AnimalSocket{socketTransform=leg,bone=legBone},new AnimalSocket{socketTransform=absent},new AnimalSocket{bone=head},null});
  animal.Init();Check(animal.GetEyesSocket==eyes&&eyes.parent==head,"animal eyes use explicit transform");Check(jaw.parent==head&&jaw.localPosition.y==2&&jaw.localEulerAngles.z==6,"jaw binding and offsets");Check(leg.parent==legBone,"arbitrary leg binding");Check(absent.parent==null,"missing animal bone safe");
  animal.Init();Check(jaw.parent==head&&jaw.localPosition.y==2,"reinitialization retains binding");
  var sheep=new AnimalBoneSocket();Set(sheep,"eyesSocket",new AnimalSocket{socketTransform=new Transform(),bone=head});sheep.Init();Check(sheep.GetEyesSocket.parent==head,"eyes only animal without combat sockets");new AnimalBoneSocket().Init();Check(true,"empty optional bindings safe");
  BaseCharacterBoneSocket shared=human;Check(shared.GetEyesSocket==human.GetEyesSocket,"shared human eye contract");shared=animal;Check(shared.GetEyesSocket==eyes,"shared animal eye contract");
  Console.WriteLine($"PASS: {count} socket binding assertions; Unity transforms/Animator are test doubles, no Play Mode.");
 }
}
