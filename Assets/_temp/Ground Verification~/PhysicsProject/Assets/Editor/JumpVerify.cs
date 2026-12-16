using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
public static class JumpVerify {
 public static void Run(){try{
  AssetDatabase.Refresh();
  var importer=(ModelImporter)AssetImporter.GetAtPath("Assets/JumpAttack_var1.fbx");
  string report="";
  foreach(bool bake in new[]{false,true}){
   var clips=importer.clipAnimations;clips[0].lockRootHeightY=bake;importer.clipAnimations=clips;importer.SaveAndReimport();
   var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/JumpAttack_var1.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
   var path="Assets/JumpTest"+(bake?"Baked":"Root")+".controller";
   var controller=AnimatorController.CreateAnimatorControllerAtPathWithClip(path,clip);
   var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/emengen_v3_model.fbx"));
   var animator=model.GetComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=true;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();animator.Update(0);
   float rootMin=float.MaxValue,rootMax=float.MinValue,footMin=float.MaxValue,footMax=float.MinValue;
   for(int i=0;i<=120;i++){
    animator.Update(clip.length/120);
    float root=model.transform.position.y;
    float foot=Mathf.Min(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y)-root;
    rootMin=Mathf.Min(rootMin,root);rootMax=Mathf.Max(rootMax,root);footMin=Mathf.Min(footMin,foot);footMax=Mathf.Max(footMax,foot);
   }
   report+=$"Bake Y={bake}: root range {rootMax-rootMin:F3}m; feet relative to root range {footMax-footMin:F3}m\n";
   UnityEngine.Object.DestroyImmediate(model);
  }
  File.WriteAllText("../jump-result.txt",report);EditorApplication.Exit(0);
 }catch(Exception e){File.WriteAllText("../jump-result.txt",e.ToString());EditorApplication.Exit(1);}}
}
