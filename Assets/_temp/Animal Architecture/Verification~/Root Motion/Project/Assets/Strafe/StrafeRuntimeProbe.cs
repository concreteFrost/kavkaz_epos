using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public class StrafeRuntimeProbe : MonoBehaviour
{
    public GameObject model;
    public RuntimeAnimatorController controller;
    public AnimationClip jump;
    public Action<string, bool> complete;
    private int checks;
    private void Check(bool value, string message)
    {
        if (!value) { complete("FAIL: " + message, false); throw new Exception(message); }
        checks++;
    }
    private IEnumerator Start()
    {
        Time.captureFramerate = 60;
        UnityEngine.Random.InitState(42);
        var source = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box,
            transform = Matrix4x4.TRS(new Vector3(0,-0.1f,0),Quaternion.identity,Vector3.one), size = new Vector3(20,0.2f,20), area = 0 };
        var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), new List<NavMeshBuildSource>{source},
            new Bounds(Vector3.zero,new Vector3(24,10,24)),Vector3.zero,Quaternion.identity);
        var nav = NavMesh.AddNavMeshData(data);
        var actor = Instantiate(model); actor.layer = 13; actor.transform.SetPositionAndRotation(new Vector3(0,0,-3),Quaternion.identity);
        var body = actor.AddComponent<CapsuleCollider>(); body.height = 2; body.radius = 0.3f; body.center = Vector3.up;
        var damage = actor.AddComponent<StrafeDamage>();
        var agent = actor.AddComponent<NavMeshAgent>(); agent.radius = 0.5f;
        var navigation = new AgentController(agent);
        var motor = actor.AddComponent<AnimalMotor>(); motor.Init(navigation,new CharacterStatsController(),damage);
        var movement = actor.AddComponent<AnimalStrafeMovement>(); movement.Init(motor,motor,navigation,damage);
        var animator = actor.GetComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var animation = actor.AddComponent<AnimalAnimatorController>(); animation.Init(animator,motor); animation.InitCombat();
        var attack = actor.AddComponent<StrafeAttack>(); attack.attack.animationInfo.clip = jump;
        var target = new GameObject("Target"); target.transform.position = Vector3.zero;
        yield return null;
        Check(agent.isOnNavMesh,"Actor must bind to synthetic NavMesh in Play Mode");
        motor.MoveCharacter(new Vector3(0,0,-0.5f));
        for(int i=0;i<15;i++){movement.SetStrafe(false);yield return null;}
        Check(agent.hasPath&&actor.transform.position.z>-2.9f,"Repeated disabled strafe mode must preserve normal approach path");
        motor.StopMovement();agent.Warp(new Vector3(0,0,-3));actor.transform.rotation=Quaternion.identity;
        motor.SetLockTarget(target.transform); movement.SetStrafe(true);
        Vector3 start = actor.transform.position;
        for (int i=0;i<30;i++) { movement.MoveLocal(-actor.transform.right); yield return null; }
        Check(actor.transform.position.x < start.x-0.3f,"Left strafe must physically move left");
        Check(animator.GetFloat(AnimatorParameters.InputHorizontal)<-0.1f,"Left movement must drive negative animation input");
        Check(animator.GetCurrentAnimatorClipInfo(0).Any(c=>c.clip.name=="wolf_strafe_l"&&c.weight>0.5f),"Left animation must use renamed wolf clip");
        Check(animator.GetBool(AnimatorParameters.IsStrafing),"Strafe bool must be active");
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Strafe"),"Animator must enter Strafe blend tree");
        start = actor.transform.position;
        for (int i=0;i<30;i++) { movement.MoveLocal(actor.transform.right); yield return null; }
        Check(actor.transform.position.x > start.x+0.3f,"Right strafe must physically move right");
        Check(animator.GetFloat(AnimatorParameters.InputHorizontal)>0.1f,"Right movement must drive positive animation input");
        Check(animator.GetCurrentAnimatorClipInfo(0).Any(c=>c.clip.name=="wolf_strafe_r"&&c.weight>0.5f),"Right animation must use renamed wolf clip");
        movement.StopStrafe();
        agent.Warp(new Vector3(0,0,-3));actor.transform.rotation=Quaternion.identity;
        var savedRandom=UnityEngine.Random.state;bool choosesRight=UnityEngine.Random.value>0.5f;UnityEngine.Random.state=savedRandom;
        Vector3 blockedSide=choosesRight?Vector3.right:Vector3.left;
        var oneWall=GameObject.CreatePrimitive(PrimitiveType.Cube);oneWall.transform.position=actor.transform.position+blockedSide*0.65f+Vector3.up;oneWall.transform.localScale=new Vector3(0.2f,2,3);
        Physics.SyncTransforms();start=actor.transform.position;movement.StartStrafe(actor.transform,target.transform);
        for(int i=0;i<20;i++)yield return null;
        Check(Vector3.Dot(actor.transform.position-start,blockedSide)<-0.25f,"Blocked side must switch movement to free side");
        movement.StopStrafe();Destroy(oneWall);yield return null;
        agent.Warp(new Vector3(0,0,-3));actor.transform.rotation=Quaternion.identity;
        float radius = Vector3.Distance(actor.transform.position,target.transform.position);
        movement.StartStrafe(actor.transform,target.transform);
        for (int i=0;i<90;i++) yield return null;
        float newRadius = Vector3.Distance(actor.transform.position,target.transform.position);
        Check(Mathf.Abs(newRadius-radius)<0.25f,"Orbit must preserve distance to target");
        Check(Vector3.Angle(actor.transform.forward,(target.transform.position-actor.transform.position).normalized)<15f,"Motor must keep facing target");
        movement.StopStrafe(); start=actor.transform.position;
        for (int i=0;i<10;i++) { movement.MoveLocal((actor.transform.position-target.transform.position).normalized); yield return null; }
        Check(Vector3.Distance(start,actor.transform.position)<0.05f,"Backward request must not create an unsupported backward step");

        agent.Warp(new Vector3(0,0,-3)); actor.transform.rotation=Quaternion.identity;
        var left=GameObject.CreatePrimitive(PrimitiveType.Cube);left.transform.position=actor.transform.position+new Vector3(-0.65f,1,0);left.transform.localScale=new Vector3(0.2f,2,3);
        var right=GameObject.CreatePrimitive(PrimitiveType.Cube);right.transform.position=actor.transform.position+new Vector3(0.65f,1,0);right.transform.localScale=new Vector3(0.2f,2,3);
        Physics.SyncTransforms(); start=actor.transform.position;
        movement.StartStrafe(actor.transform,target.transform);
        for(int i=0;i<30;i++)yield return null;
        Check(Vector3.Distance(start,actor.transform.position)<0.05f,"Two blocked sides must stop movement");
        Check(Mathf.Abs(motor.StrafeInput)<0.01f,"Blocked movement must stop strafe animation input");
        movement.StopStrafe(); Destroy(left); Destroy(right); yield return null;

        agent.Warp(new Vector3(9,0,-3)); target.transform.position=new Vector3(9,0,0); actor.transform.rotation=Quaternion.identity;
        for(int i=0;i<30;i++){movement.MoveLocal(Vector3.right);yield return null;}
        Check(agent.isOnNavMesh&&actor.transform.position.x<9.5f,"Strafe must stop before NavMesh edge");
        movement.StopStrafe();agent.Warp(new Vector3(0,0,-3));target.transform.position=Vector3.zero;actor.transform.rotation=Quaternion.identity;
        movement.StartStrafe(actor.transform,target.transform);yield return new WaitForSeconds(0.2f);
        damage.IsDamaged=true;yield return new WaitForSeconds(0.1f);start=actor.transform.position;
        yield return new WaitForSeconds(0.2f);
        Check(movement.strafeCoroutine==null&&Vector3.Distance(start,actor.transform.position)<0.05f,"Damage must cancel orbit without residual movement");
        damage.IsDamaged=false;

        agent.Warp(new Vector3(0,0,-3));actor.transform.rotation=Quaternion.identity;movement.SetStrafe(true);
        movement.StartStrafe(actor.transform,target.transform);yield return new WaitForSeconds(0.1f);
        start=actor.transform.position;attack.IsAttacking=true;animation.PlayAttack(attack.attack);
        yield return new WaitForSeconds(1.2f);
        Check(attack.ended==1&&!motor.StopMove&&!motor.BlockRotation,"Attack Behaviour must complete and release motor after strafe");
        Check(movement.strafeCoroutine==null,"Attack must stop active strafe coroutine");
        Check(Vector3.Distance(start,actor.transform.position)>1f,"JumpBite root motion must still move agent after strafe");
        Check(animator.GetLayerWeight(1)==0&&!animator.applyRootMotion,"Attack exit must release combat layer and root motion");
        movement.StartStrafe(actor.transform,target.transform);yield return new WaitForSeconds(0.1f);
        Check(movement.strafeCoroutine!=null,"Disable test must start from active strafe");
        movement.enabled=false;yield return null;
        Check(!motor.IsStrafing&&Mathf.Abs(motor.StrafeInput)<0.01f,"Disabling capability must reset local movement state");
        nav.Remove();Destroy(data);Destroy(actor);Destroy(target);
        complete("PASS: "+checks+" native Play Mode assertions with actual animal motor, strafe capability, Animator and NavMeshAgent.",true);
    }
}
