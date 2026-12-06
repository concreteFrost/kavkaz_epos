using System;
using UnityEngine;
using UnityEngine.AI;

namespace UnityEngine
{
    public class Animator { }
    public class Transform { public Vector3 position; }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z) { this.x=x;this.y=y;this.z=z; }
        public static Vector3 zero => new Vector3();
        public float sqrMagnitude => x*x+y*y+z*z;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static float Distance(Vector3 a,Vector3 b) => (a-b).magnitude;
    }
    public static class Random { public static int Range(int a,int b) => a; }
}
namespace UnityEngine.AI
{
    public enum NavMeshPathStatus { PathComplete,PathPartial,PathInvalid }
    public enum ObstacleAvoidanceType { LowQualityObstacleAvoidance }
    public struct NavMeshHit { public Vector3 position; }
    public struct NavMeshQueryFilter { public int agentTypeID,areaMask; }
    public static class NavMesh
    {
        public const int AllAreas=-1;
        public static NavMeshQueryFilter lastFilter;
        public static bool SamplePosition(Vector3 p,out NavMeshHit hit,float distance,int area) { hit=new NavMeshHit{position=p};return true; }
        public static bool SamplePosition(Vector3 p,out NavMeshHit hit,float distance,NavMeshQueryFilter filter) { lastFilter=filter;hit=new NavMeshHit{position=p};return true; }
    }
    public class NavMeshPath
    {
        public Vector3[] points=new Vector3[0];
        public static bool zeroOnInsufficient;
        public static int cornerArrayReads;
        public NavMeshPathStatus status;
        public int GetCornersNonAlloc(Vector3[] results)
        {
            if(zeroOnInsufficient && results.Length<points.Length)return 0;
            int count=Math.Min(results.Length,points.Length);Array.Copy(points,results,count);return count;
        }
        public Vector3[] corners { get { cornerArrayReads++;return (Vector3[])points.Clone(); } }
    }
    public class NavMeshAgent
    {
        public bool enabled=true,isOnNavMesh=true;
        public bool isActiveAndEnabled=>enabled;
        public bool updatePosition,updateRotation,autoBraking,autoTraverseOffMeshLink,pathPending,hasPath,isStopped,isOnOffMeshLink;
        public int agentTypeID,areaMask,avoidancePriority;
        public float angularSpeed,acceleration,stoppingDistance,speed,remainingDistance;
        public Vector3 velocity,desiredVelocity,nextPosition;
        public Transform transform=new Transform();
        public NavMeshPathStatus pathStatus=NavMeshPathStatus.PathComplete;
        public ObstacleAvoidanceType obstacleAvoidanceType;
        public int calculations,assignments,resets;
        public bool calculateResult=true;
        public Vector3[] testCorners={new Vector3(),new Vector3(3,0,0),new Vector3(3,0,4)};
        public bool CalculatePath(Vector3 destination,NavMeshPath path) { calculations++;path.points=testCorners;path.status=pathStatus;return calculateResult; }
        public bool SetPath(NavMeshPath path) { assignments++;hasPath=true;return true; }
        public void ResetPath() { resets++;hasPath=false; }
        public bool SetDestination(Vector3 p) => true;
        public void Move(Vector3 p) { }
        public void CompleteOffMeshLink() { isOnOffMeshLink=false; }
    }
}
public static class NavigationRegression
{
    private static int checks;
    private static void Check(bool value,string message) { if(!value)throw new Exception(message);checks++; }
    public static int Main()
    {
        var native=new NavMeshAgent {agentTypeID=42,areaMask=5};var agent=new AgentController(native);
        Check(native.updatePosition&&!native.updateRotation,"Motor must own rotation");
        var animalNative=new NavMeshAgent{speed=3,agentTypeID=42,areaMask=5};
        var animalAgent=new AgentController(animalNative,autoTraverseOffMeshLink:true);
        Check(native.acceleration==80 && animalNative.acceleration==native.acceleration,"Animals must use human acceleration");
        Check(animalNative.stoppingDistance==native.stoppingDistance && native.stoppingDistance==0.8f,"Animals must use human stopping distance");
        Check(animalNative.angularSpeed==native.angularSpeed && animalNative.autoBraking==native.autoBraking && animalNative.obstacleAvoidanceType==native.obstacleAvoidanceType,"Movement agent setup must be shared");
        Check(!native.autoTraverseOffMeshLink && animalNative.autoTraverseOffMeshLink,"Link traversal must match each motor's capabilities");
        Check(animalNative.speed==3 && animalNative.agentTypeID==42 && animalNative.areaMask==5,"Shared setup must retain speed, agent type, and allowed areas");
        Check(agent.TryProjectToNavMesh(new Vector3(4,0,4),1,out _),"Projection failed");
        Check(NavMesh.lastFilter.agentTypeID==42&&NavMesh.lastFilter.areaMask==5,"Projection must keep agent filter");
        Check(agent.TryGetPathDistance(new Vector3(3,0,4),out float length)&&length==7,"Route length must include corners");
        Check(native.assignments==0&&!native.hasPath,"Distance query must not start movement");
        int calculated=native.calculations;
        Check(agent.TryMoveTo(new Vector3(3,0,4),out length)&&length==7,"Chase route rejected");
        Check(native.calculations==calculated+1&&native.assignments==1,"Chase must calculate and assign route once");
        Check(NavMeshPath.cornerArrayReads==0,"Normal path must use corner buffer");
        native.stoppingDistance=8;int assigned=native.assignments;
        Check(agent.TryMoveTo(new Vector3(3,0,4),out length)&&length==7,"Close target must remain reachable");
        Check(native.assignments==assigned&&!native.hasPath,"Close reachable path must stop without assigning a route");
        Check(!agent.TryMoveTo(new Vector3(3,0,4)),"Patrol must still reject a destination within stopping distance");
        native.stoppingDistance=0;native.testCorners=new Vector3[33];
        for(int i=0;i<native.testCorners.Length;i++)native.testCorners[i]=new Vector3(i,0,0);
        Check(agent.TryGetPathDistance(new Vector3(32,0,0),out length)&&length==32,"Truncated buffer must grow before measuring");
        Check(NavMeshPath.cornerArrayReads==0,"Growing a truncated buffer must not read allocating corners property");
        NavMeshPath.zeroOnInsufficient=true;native.testCorners=new Vector3[129];
        for(int i=0;i<native.testCorners.Length;i++)native.testCorners[i]=new Vector3(i,0,0);
        Check(agent.TryGetPathDistance(new Vector3(128,0,0),out length)&&length==128,"Insufficient-buffer fallback must measure full path");
        Check(NavMeshPath.cornerArrayReads==1,"Fallback must read full corners only once");
        for(int i=0;i<20;i++)Check(agent.TryGetPathDistance(new Vector3(128,0,0),out length)&&length==128,"Buffered repeated path measurement changed");
        Check(NavMeshPath.cornerArrayReads==1,"Full corner buffer must be reused");
        native.pathStatus=NavMeshPathStatus.PathPartial;assigned=native.assignments;
        Check(!agent.TryMoveTo(new Vector3(9,0,0),out length)&&native.assignments==assigned,"Partial path must not be followed");
        native.pathStatus=NavMeshPathStatus.PathComplete;native.calculateResult=false;
        Check(!agent.TryGetPathDistance(new Vector3(9,0,0),out _),"Failed path must remain unreachable");
        native.enabled=false;calculated=native.calculations;
        Check(!agent.TryGetPathDistance(new Vector3(9,0,0),out _)&&native.calculations==calculated,"Disabled agent must not calculate paths");
        Console.WriteLine("PASS: "+checks+" navigation assertions against the real AgentController source; native NavMesh calls are test doubles.");return 0;
    }
}
