using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace UnityEngine
{
    public class MinAttribute : Attribute { public MinAttribute(float value) {} }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string value) {} }
    public class Transform { public Vector3 position; }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x=x; this.y=y; this.z=z; }
        public static Vector3 zero => new Vector3();
        public float sqrMagnitude => x*x+y*y+z*z;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static float Distance(Vector3 a, Vector3 b) => (a-b).magnitude;
    }
    public static class Time { public static float time; }
    public static class Mathf
    {
        public static float Max(float a,float b) => Math.Max(a,b);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
    }
    public static class Random
    {
        public static float sample;
        public static int Range(int a,int b) => a;
        public static float Range(float a,float b) => a+(b-a)*sample;
    }
}
namespace UnityEngine.AI
{
    public enum NavMeshPathStatus { PathComplete, PathPartial, PathInvalid }
    public enum ObstacleAvoidanceType { LowQualityObstacleAvoidance }
    public struct NavMeshHit { public Vector3 position; }
    public struct NavMeshQueryFilter { public int agentTypeID, areaMask; }
    public static class NavMesh
    {
        public const int AllAreas=-1;
        public static int samples;
        public static bool found=true;
        public static Vector3? projection;
        public static NavMeshQueryFilter lastFilter;
        public static bool SamplePosition(Vector3 p,out NavMeshHit hit,float radius,int mask)
        { return SamplePosition(p,out hit,radius,new NavMeshQueryFilter {areaMask=mask}); }
        public static bool SamplePosition(Vector3 p,out NavMeshHit hit,float radius,NavMeshQueryFilter filter)
        {
            samples++; lastFilter=filter;
            hit=new NavMeshHit {position=projection ?? p}; return found;
        }
    }
    public class NavMeshPath
    {
        public Vector3[] points=Array.Empty<Vector3>();
        public NavMeshPathStatus status;
        public static bool zeroOnInsufficient;
        public static int arrayReads;
        public int GetCornersNonAlloc(Vector3[] buffer)
        {
            if (zeroOnInsufficient && buffer.Length<points.Length) return 0;
            int n=Math.Min(buffer.Length,points.Length); Array.Copy(points,buffer,n); return n;
        }
        public Vector3[] corners { get { arrayReads++; return (Vector3[])points.Clone(); } }
    }
    public class Reply
    {
        public bool success=true;
        public NavMeshPathStatus status=NavMeshPathStatus.PathComplete;
        public Vector3[] corners;
    }
    public class NavMeshAgent
    {
        public bool enabled=true, isOnNavMesh=true;
        public bool isActiveAndEnabled=>enabled;
        public bool updatePosition,updateRotation,autoBraking,autoTraverseOffMeshLink,pathPending,hasPath,isStopped,isOnOffMeshLink;
        public int agentTypeID,areaMask=1,avoidancePriority;
        public float angularSpeed,acceleration,stoppingDistance,speed,remainingDistance;
        public Vector3 velocity,desiredVelocity,nextPosition,lastDestination;
        public Transform transform=new Transform();
        public NavMeshPathStatus pathStatus=NavMeshPathStatus.PathComplete;
        public ObstacleAvoidanceType obstacleAvoidanceType;
        public int calculations,assignments,resets;
        public bool acceptsPath=true;
        public readonly Queue<Reply> replies=new Queue<Reply>();
        public bool CalculatePath(Vector3 destination,NavMeshPath path)
        {
            calculations++;lastDestination=destination;
            Reply r=replies.Count>0 ? replies.Dequeue() : new Reply();
            path.status=r.status;path.points=r.corners ?? new[] {nextPosition,destination};return r.success;
        }
        public bool SetPath(NavMeshPath path) { assignments++;hasPath=acceptsPath;return acceptsPath; }
        public bool Raycast(Vector3 p,out NavMeshHit hit) { hit=default;return false; }
        public void ResetPath() { resets++;hasPath=false; }
        public void Move(Vector3 p) {}
        public void CompleteOffMeshLink() { isOnOffMeshLink=false; }
    }
}
public static class NavigationCacheRegression
{
    private static int checks;
    private static Vector3 P(float x,float y=0,float z=0) => new Vector3(x,y,z);
    private static void Check(bool condition,string message) { if(!condition)throw new Exception(message);checks++; }
    private static bool Near(float a,float b) => Math.Abs(a-b)<.0001f;
    private static AgentController Create(out NavMeshAgent native,out AgentNavigationSettings settings)
    {
        Time.time=0;UnityEngine.Random.sample=0;
        NavMesh.samples=0;NavMesh.found=true;NavMesh.projection=null;
        NavMeshPath.zeroOnInsufficient=false;NavMeshPath.arrayReads=0;
        native=new NavMeshAgent {agentTypeID=42,areaMask=5,speed=3};
        settings=new AgentNavigationSettings {updateSpread=0};
        return new AgentController(native,navigationSettings:settings);
    }
    private static void SharedCache()
    {
        var agent=Create(out var native,out var settings);
        Check(native.acceleration==80 && native.stoppingDistance==.8f,"Common movement configuration changed");
        Check(!native.updateRotation && native.updatePosition && native.angularSpeed==0,"Rotation must remain motor-owned");
        Check(native.speed==3 && native.agentTypeID==42 && native.areaMask==5,"Agent settings must be retained");
        Check(agent.TryGetPathDistance(P(5),out var distance) && distance==5,"Distance query failed");
        Check(native.assignments==0 && !native.hasPath,"Checking reachability must not start moving");
        Check(agent.TryMoveTo(P(5),out distance) && distance==5,"Move must use checked route");
        Check(native.calculations==1 && NavMesh.samples==1 && native.assignments==1,"Check and move must share calculation");
        for(int i=0;i<1000;i++) { agent.TryGetPathDistance(P(5),out _);agent.TryMoveTo(P(5),out _); }
        Check(native.calculations==1 && NavMesh.samples==1 && native.assignments==1,"Per-frame calls must reuse path and assignment");
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<1000;i++) { agent.TryGetPathDistance(P(5),out _);agent.TryMoveTo(P(5),out _); }
        long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        Check(allocated==0,"Cached managed path must not allocate with test doubles");
        agent.StopAgent();Check(!native.hasPath,"State exit must stop movement");
        Check(agent.TryGetPathDistance(P(5),out _) && native.calculations==1,"State exit must keep path cache");
        Check(agent.TryMoveTo(P(5),out _) && native.assignments==2 && native.calculations==1,"Reentry must restore path without recalculation");
        Time.time=.19f;agent.TryGetPathDistance(P(5.1f),out _);
        Check(native.calculations==1,"Small target movement must respect interval");
        Time.time=.21f;agent.TryMoveTo(P(5.1f),out _);
        Check(native.calculations==2 && native.assignments==3,"Expired route must update once and reapply");
        Check(NavMesh.lastFilter.agentTypeID==42 && NavMesh.lastFilter.areaMask==5,"Projection must use agent filter");
        native.areaMask=7;agent.TryGetPathDistance(P(5.1f),out _);
        Check(native.calculations==3 && NavMesh.lastFilter.areaMask==7,"Area change must invalidate cache");
        native.agentTypeID=8;agent.TryGetPathDistance(P(5.1f),out _);
        Check(native.calculations==4 && NavMesh.lastFilter.agentTypeID==8,"Type change must invalidate cache");
        agent.TryGetPathDistance(P(10),out _);Check(native.calculations==5,"Target teleport must invalidate immediately");
        native.nextPosition=P(4);agent.TryGetPathDistance(P(10),out _);
        Check(native.calculations==6,"Agent teleport must invalidate immediately");
        agent.DisableAgent();Check(!agent.TryGetPathDistance(P(10),out _) && native.calculations==6,"Disabled agent must not query navigation");
        agent.EnableAgent();Check(agent.TryGetPathDistance(P(10),out _) && native.calculations==7,"Enable must invalidate old route");
        native.isOnOffMeshLink=true;agent.SetStartJump();agent.FinishJump();agent.TryGetPathDistance(P(10),out _);
        Check(!native.isOnOffMeshLink && native.updatePosition && native.calculations==8,"Landing must complete link and invalidate route");
        var second=new AgentController(new NavMeshAgent(),navigationSettings:settings);
        second.TryGetPathDistance(P(10),out _);Check(native.calculations==8,"Other actor must have independent cache");
        Check(NavMeshPath.arrayReads==0,"Normal route must not allocate corners property");
    }
    private static void FailureAndTiming()
    {
        var agent=Create(out var native,out var settings);NavMesh.found=false;
        Check(!agent.TryGetPathDistance(P(5),out _),"Missing NavMesh must fail");
        for(int i=0;i<100;i++) {agent.TryGetPathDistance(P(5),out _);agent.TryMoveTo(P(5),out _);agent.StopAgent();}
        Check(NavMesh.samples==1 && native.calculations==0,"Failures must be shared and cached across stops");
        NavMesh.found=true;Time.time=.21f;
        Check(agent.TryMoveTo(P(5),out _) && native.calculations==1,"Expired failure must recover");
        Time.time=.5f;native.replies.Enqueue(new Reply {success=false});
        Check(!agent.TryGetPathDistance(P(5),out _),"Failed calculation must fail");
        Check(!agent.TryMoveTo(P(5),out _) && native.calculations==2,"Failed calculation must not retry each frame");
        agent=Create(out native,out settings);settings.updateSpread=.05f;UnityEngine.Random.sample=.5f;
        agent.TryGetPathDistance(P(5),out _);Time.time=.21f;agent.TryGetPathDistance(P(5),out _);
        Check(native.calculations==1,"Spread must stagger refreshes");
        Time.time=.226f;agent.TryGetPathDistance(P(5),out _);Check(native.calculations==2,"Spread must not suppress refresh forever");
    }
    private static void ApproachPoints()
    {
        var agent=Create(out var native,out var settings);NavMesh.projection=P(5);
        Check(agent.TryGetPathDistance(P(5.5f),out var distance) && Near(distance,5.5f),"Target beyond edge must retain real distance");
        Check(agent.TryMoveTo(P(5.5f),out _) && Near(native.lastDestination.x,5),"Movement must target NavMesh approach point");
        Time.time=1;
        Check(agent.TryGetPathDistance(P(5.5f,1),out distance) && Near(distance,5+(float)Math.Sqrt(1.25)),"Railing target must use deck without hiding vertical distance");
        Time.time=2;int calculated=native.calculations;
        Check(!agent.TryGetPathDistance(P(6.01f),out _) && native.calculations==calculated,"Distant horizontal projection must be rejected before path query");
        Time.time=3;Check(!agent.TryGetPathDistance(P(5,1.51f),out _),"Another high floor must not count as approach");
        Time.time=4;NavMesh.projection=P(5,.31f);
        Check(!agent.TryGetPathDistance(P(5),out _),"Projection above allowed height must fail");
        Time.time=5;NavMesh.projection=P(5,-1.5f);
        Check(agent.TryGetPathDistance(P(5),out _),"Configured height boundary must remain reachable");
        Time.time=6;settings.maxHorizontalOffset=-1;NavMesh.projection=P(5.5f);
        Check(!agent.TryGetPathDistance(P(5),out _),"Negative radius must clamp to zero");
        agent=Create(out native,out settings);
        Check(agent.TryMoveTo(P(.5f),out distance) && Near(distance,.5f) && native.assignments==0,"Approach within stop distance remains reachable without moving");
        Check(!agent.TryMoveTo(P(.5f)),"Patrol must reject too-close points");
        Check(agent.TryMoveTo(P(2)) && native.calculations==2,"Another patrol candidate must be checked even within moving-target tolerance");
        Check(agent.TryMoveTo(P(2)) && native.calculations==2,"Same patrol candidate must reuse cache");
        agent.ResetAgent();agent.TryGetPathDistance(P(2),out _);
        Check(native.calculations==3,"Explicit reset must invalidate cache while ordinary stop retains it");
    }
    private static void PartialPaths()
    {
        var agent=Create(out var native,out var settings);NavMesh.projection=P(5.2f);
        native.replies.Enqueue(new Reply {status=NavMeshPathStatus.PathPartial,corners=new[] {P(0),P(4.5f)}});
        Check(agent.TryGetPathDistance(P(5.2f),out var distance) && Near(distance,5.2f),"Reachable partial endpoint near target must be usable");
        Check(native.calculations==2 && Near(native.lastDestination.x,4.5f),"Partial fallback must check complete route to reachable endpoint");
        agent.TryMoveTo(P(5.2f),out _);
        Check(native.calculations==2 && native.assignments==1,"Partial fallback result must be cached and used");
        Time.time=1;native.replies.Enqueue(new Reply {status=NavMeshPathStatus.PathPartial,corners=new[] {P(0),P(3)}});
        Check(!agent.TryGetPathDistance(P(5.2f),out _) && native.calculations==3,"Distant partial endpoint must not bypass reachability");
        Time.time=2;native.replies.Enqueue(new Reply {status=NavMeshPathStatus.PathPartial,corners=new[] {P(0),P(4.5f)}});
        native.replies.Enqueue(new Reply {status=NavMeshPathStatus.PathPartial});
        Check(!agent.TryGetPathDistance(P(5.2f),out _) && native.calculations==5,"Fallback must stop after bounded second query");
        Time.time=3;native.replies.Enqueue(new Reply {status=NavMeshPathStatus.PathInvalid});
        Check(!agent.TryGetPathDistance(P(5.2f),out _),"Invalid route must fail");
        Time.time=4;native.replies.Enqueue(new Reply {corners=Array.Empty<Vector3>()});
        Check(!agent.TryGetPathDistance(P(5.2f),out _),"Empty route must not pretend arrival");
    }
    private static void CornerBuffers()
    {
        var agent=Create(out var native,out var settings);
        var corners=new Vector3[33];for(int i=0;i<corners.Length;i++)corners[i]=P(i);
        native.replies.Enqueue(new Reply {corners=corners});
        Check(agent.TryGetPathDistance(P(32),out var distance) && distance==32,"Growing buffer must retain full route length");
        Check(NavMeshPath.arrayReads==0,"Normal buffer growth must not read allocating property");
        NavMeshPath.zeroOnInsufficient=true;corners=new Vector3[129];for(int i=0;i<corners.Length;i++)corners[i]=P(i);
        native.replies.Enqueue(new Reply {corners=corners});
        Check(agent.TryGetPathDistance(P(128),out distance) && distance==128,"Unity zero-on-small-buffer fallback must retain route length");
        Check(NavMeshPath.arrayReads==1,"Full corners may be read once when required to grow buffer");
        Time.time=1;native.replies.Enqueue(new Reply {corners=corners});agent.TryGetPathDistance(P(128),out _);
        Check(NavMeshPath.arrayReads==1,"Grown buffer must be reused");
        native.isOnNavMesh=false;int calculated=native.calculations;
        Check(!agent.TryGetPathDistance(P(128),out _) && native.calculations==calculated,"Off-mesh agent must not calculate paths");
    }
    public static int Main()
    {
        SharedCache();FailureAndTiming();ApproachPoints();PartialPaths();CornerBuffers();
        Console.WriteLine("PASS: "+checks+" checks against production AgentController/AgentPathCache/AgentNavigationSettings; native NavMesh is a test double. No Play Mode used.");
        return 0;
    }
}
