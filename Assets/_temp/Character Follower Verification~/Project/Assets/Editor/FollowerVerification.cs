using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public sealed class TestInteractor : IPlayerInteractor
{
    public ICharacterLifeCycle LifeCycleController { get; set; }
    public PlayerMotor Motor { get; set; }
    public CharacterStatsController StatsController { get; } = new CharacterStatsController();
    public CharacterStatsModifier StatsModifier { get; } = new CharacterStatsModifier();
}
[Serializable] public sealed class LegacyCharactersState
{
    public List<EnemyState> enemyStates = new List<EnemyState>();
    public List<EnemyState> animalStates = new List<EnemyState>();
    public List<FriendlyNpcState> friendlyNpcStates = new List<FriendlyNpcState>();
}
public sealed class LegacyBinder : SerializationBinder
{
    public override Type BindToType(string assemblyName, string typeName) =>
        typeName == typeof(LegacyCharactersState).FullName ? typeof(CharactersState) : Type.GetType(typeName + ", " + assemblyName);
}
[InitializeOnLoad] public static class FollowerVerification
{
    static FollowerVerification()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("RunFollowerVerification",false)) return;
            SessionState.SetBool("RunFollowerVerification",false);
            Run();
        };
    }
    private static readonly List<GameObject> objects = new List<GameObject>();
    private static readonly List<string> results = new List<string>();
    private sealed class Rig
    {
        public GameObject root;
        public NavMeshAgent agent;
        public AnimalFriendlyServiceLocator locator;
        public AnimalFriendlyBrain brain;
        public FriendlyAnimalFollowState follow;
        public BaseCharacterFollower manager;
        public QuestCharacterFollower follower;
    }
    private static GameObject New(string name)
    {
        var obj = new GameObject(name); objects.Add(obj); return obj;
    }
    private static FieldInfo Field(object obj,string name)
    {
        for(Type type=obj.GetType();type!=null;type=type.BaseType)
        {
            var field=type.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            if(field!=null)return field;
        }
        throw new Exception("Missing field: "+name);
    }
    private static void Set(object obj,string name,object value)=>Field(obj,name).SetValue(obj,value);
    private static object Get(object obj,string name)=>Field(obj,name).GetValue(obj);
    private static void Check(bool success,string message)
    {
        if(!success)throw new Exception(message);
        results.Add("PASS "+message);
    }
    private static Rig CreateRig(Transform parent,QuestSO quest,string id,bool connectManager=true)
    {
        var rig=new Rig(); rig.root=New("Animal "+id); rig.root.transform.SetParent(parent);
        rig.root.AddComponent<UniqueId>().uniqueId=id;
        rig.agent=rig.root.AddComponent<NavMeshAgent>(); rig.agent.speed=1f;
        rig.root.AddComponent<BoxCollider>();
        var body=rig.root.AddComponent<Rigidbody>(); body.isKinematic=true;body.useGravity=false;
        var motor=rig.root.AddComponent<AnimalMotor>();
        var animator=rig.root.AddComponent<AnimalAnimatorController>();
        var states=New("States"); states.transform.SetParent(rig.root.transform);
        var idle=states.AddComponent<FriendlyAnimalStationaryIdleState>();
        rig.follow=states.AddComponent<FriendlyAnimalFollowState>();
        rig.brain=states.AddComponent<AnimalFriendlyBrain>(); Set(rig.brain,"idle",idle);
        var core=New("Core"); core.transform.SetParent(rig.root.transform);


        rig.follower=rig.root.AddComponent<QuestCharacterFollower>();
        rig.follower.quest=quest;
        rig.manager=rig.follower;
        Set(rig.manager,"followState",rig.follow);Set(rig.manager,"deliveredIdle",idle);
        rig.locator=rig.root.AddComponent<AnimalFriendlyServiceLocator>();
        Set(rig.locator,"agent",rig.agent);Set(rig.locator,"motor",motor);
        Set(rig.locator,"animator",rig.root.AddComponent<Animator>());
        Set(rig.locator,"animatorController",animator);Set(rig.locator,"brain",rig.brain);
        if(connectManager)Set(rig.locator,"followManager",rig.manager);
        return rig;
    }
    private static void Repath(Rig rig){rig.follow.Run();}
    private static void StepPhysics()
    {
        Physics.SyncTransforms();var old=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;Physics.Simulate(Time.fixedDeltaTime);Physics.simulationMode=old;
    }
    public static async void Run()
    {
        if(!EditorApplication.isPlaying)
        {
            SessionState.SetBool("RunFollowerVerification",true);EditorApplication.EnterPlaymode();return;
        }
        int exitCode=0;NavMeshDataInstance meshInstance=default;
        try
        {
            var sources=new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=new Vector3(40f,0.2f,40f),transform=Matrix4x4.TRS(new Vector3(0f,-0.1f,0f),Quaternion.identity,Vector3.one)},
                new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=new Vector3(10f,0.2f,10f),transform=Matrix4x4.TRS(new Vector3(40f,-0.1f,0f),Quaternion.identity,Vector3.one)}
            };
            sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=new Vector3(4f,0.2f,4f),transform=Matrix4x4.TRS(new Vector3(-8f,-0.1f,35f),Quaternion.identity,Vector3.one)});
            sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=new Vector3(4f,0.2f,4f),transform=Matrix4x4.TRS(new Vector3(-3.5f,-0.1f,35f),Quaternion.identity,Vector3.one)});
            meshInstance=NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),sources,new Bounds(Vector3.zero,new Vector3(100,10,100)),Vector3.zero,Quaternion.identity));
            var quests=New("Quests").AddComponent<GlobalQuestManager>();GlobalQuestManager.Instance=quests;
            var quest=ScriptableObject.CreateInstance<QuestSO>();quest.id="delivery";
            var characters=New("Characters").AddComponent<CharactersManager>();
            var rig=CreateRig(characters.transform,quest,"animal");
            Check(!rig.manager.CanFollow,"manager stays uninitialized until locator chain runs");
            characters.Init();
            Check(rig.manager.CanFollow,"CharactersManager initializes locator then follow manager");
            Check(ReferenceEquals(Get(rig.follow,"context"),Get(rig.brain,"context")),"brain and follow state share the injected context");
            Check(rig.follower.CanInteract() && !rig.follower.HasInteracted,"interaction prompt is available before NPC dialogue");

            Check(quests.allQuests.Count == 0,"approaching animal does not start quest automatically");
            var optional=CreateRig(characters.transform,quest,"optional",false);optional.root.transform.position=new Vector3(-12,0,0);
            optional.locator.Init();
            Check(Get(optional.brain,"context")!=null&&!optional.manager.CanFollow,"ordinary friendly animal works without optional follow manager");
            characters.Init();

            var player=New("Player");player.transform.position=new Vector3(10,0,0);
            var lifecycle=player.AddComponent<PlayerLifecycle>();
            var picker=new TestInteractor{LifeCycleController=lifecycle,Motor=player.AddComponent<PlayerMotor>()};
            rig.follower.Interact(picker);Repath(rig);
            Check(rig.manager.IsFollowing&&rig.agent.hasPath,"E starts following over real NavMesh");
            var animalMotor=rig.root.GetComponent<AnimalMotor>();
            var motorUpdate=typeof(AnimalMotor).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);
            Check(animalMotor.IsSprinting,"distant player enables sprint");
            motorUpdate.Invoke(animalMotor,null);
            Check(Mathf.Approximately(rig.agent.speed,4f),"statless animal uses configured running speed");
            rig.agent.velocity=new Vector3(4f,0f,0f);
            await System.Threading.Tasks.Task.Delay(100);
            Check(animalMotor.InputMagnitude>AnimatorParameters.walkSpeed,"statless running velocity produces running animation parameter");
            rig.agent.velocity=Vector3.zero;
            player.transform.position=new Vector3(4f,0f,0f);Repath(rig);motorUpdate.Invoke(animalMotor,null);
            Check(!animalMotor.IsSprinting&&Mathf.Approximately(rig.agent.speed,1f),"closer player restores walking speed");
            player.transform.position=new Vector3(10f,0f,0f);Repath(rig);
            rig.follow.Exit();motorUpdate.Invoke(animalMotor,null);
            Check(!animalMotor.IsSprinting&&Mathf.Approximately(rig.agent.speed,1f),"state exit resets sprint and walking speed");
            rig.follow.Enter();Repath(rig);
            Check(quests.allQuests.Count == 1 && quests.allQuests[0].state.isStarted,"E starts unaccepted quest without NPC dialogue");
            quests.StartNewQuest(quest);
            Check(quests.allQuests.Count == 1,"later quest acceptance does not duplicate existing quest");
            rig.locator.Init();
            Check(rig.manager.IsFollowing&&rig.agent.hasPath,"repeated locator initialization preserves running escort");
            Check(!rig.follower.CanInteract()&&BaseCharacterFollower.HasActiveFollowers,"running escort disables repeat interaction and blocks travel");
            rig.manager.enabled=false;
            Check(BaseCharacterFollower.HasActiveFollowers,"disabling follower cannot bypass escort travel restriction");
            rig.manager.enabled=true;Repath(rig);
            Check(rig.agent.hasPath&&BaseCharacterFollower.HasActiveFollowers,"reenabling manager resumes following");

            string message=null;Bonfire.BonfireMessage+=value=>message=value;
            Check(!BonfireManager.CanFastTravel()&&message=="Быстрое перемещение недоступно во время сопровождения","fast travel reports escort restriction");
            var fires=New("Bonfires").AddComponent<BonfireManager>();var fire=New("Fire").AddComponent<Bonfire>();fire.id="fire";fires.bonfires.Add(fire);
            fires.FastTravel("fire");
            var last=New("Last").AddComponent<LastBonfire>();Set(last,"travelLevel",ScriptableObject.CreateInstance<BiomInfoSO>());last.Interact(picker);
            Check(SceneTransitionManager.Instance.TravelCalls==0,"both bonfire travel paths respect restriction");
            player.transform.position=new Vector3(40,0,0);Repath(rig);
            Check(!rig.agent.hasPath&&rig.manager.IsFollowing,"unreachable player causes waiting");
            player.transform.position=new Vector3(10,0,0);Repath(rig);Check(rig.agent.hasPath,"following resumes when path returns");
            player.transform.position=new Vector3(1,0,0);Repath(rig);Check(!rig.agent.hasPath,"animal stops near player");
            player.transform.position=new Vector3(2.5f,0,0);Repath(rig);Check(!rig.agent.hasPath,"resume distance prevents jitter");
            rig.agent.Warp(new Vector3(8f,0f,0f));
            await System.Threading.Tasks.Task.Delay(100);
            Vector3 deathPosition=rig.root.transform.position;
            lifecycle.PlayerDied?.Invoke();
            Check(rig.manager.Status==CharacterFollowStatus.WaitingForRespawn&&!rig.follower.CanInteract(),"death enters waiting state and prevents interaction");
            Check(Vector3.Distance(rig.root.transform.position,deathPosition)<0.01f&&!rig.agent.hasPath,"death stops companion without teleport");
            await System.Threading.Tasks.Task.Delay(100);
            Check(Vector3.Distance(rig.root.transform.position,deathPosition)<0.01f,"companion stays still during death transition");
            var pendingReset=characters.SaveCharacters().friendlyAnimalStates.Find(x=>x.animalId=="animal");
            Check(new Vector3(pendingReset.position[0],pendingReset.position[1],pendingReset.position[2]).sqrMagnitude<0.1f,"death snapshot stores reset position without moving companion");
            rig.manager.enabled=false;rig.manager.enabled=true;
            Check(rig.manager.Status==CharacterFollowStatus.WaitingForRespawn&&!rig.agent.hasPath,"reenabling companion preserves waiting for respawn");
            lifecycle.Respawned?.Invoke();
            Check(rig.manager.Status==CharacterFollowStatus.NotStarted&&rig.root.transform.position.sqrMagnitude<0.1f&&!BaseCharacterFollower.HasActiveFollowers,"respawn without scene reload resets companion position and behaviour");
            Check(rig.follower.CanInteract(),"E can restart escort after respawn");
            rig.follower.Interact(picker);rig.agent.Warp(new Vector3(8f,0f,0f));
            rig.manager.enabled=false;
            lifecycle.PlayerDied?.Invoke();
            Check(rig.manager.Status==CharacterFollowStatus.WaitingForRespawn,"disabled follower still receives player death");
            lifecycle.Respawned?.Invoke();
            Check(rig.manager.Status==CharacterFollowStatus.ResetPending,"disabled follower defers physical reset until enabled");
            rig.manager.enabled=true;
            Check(rig.follower.CanInteract()&&rig.root.transform.position.sqrMagnitude<0.1f,"reenabling after missed respawn resets companion");
            rig.follower.Interact(picker);lifecycle.PlayerDied?.Invoke();
            rig.agent.enabled=false;lifecycle.Respawned?.Invoke();
            Check(rig.manager.Status==CharacterFollowStatus.ResetPending&&rig.manager.PendingRespawnPosition.HasValue,"failed warp keeps pending reset instead of pretending to finish");
            rig.manager.enabled=false;rig.agent.enabled=true;rig.manager.enabled=true;
            Check(rig.follower.CanInteract()&&!rig.manager.PendingRespawnPosition.HasValue,"deferred reset succeeds after navigation reactivation");

            player.transform.position=new Vector3(10,0,0);rig.follower.Interact(picker);rig.agent.Warp(new Vector3(8,0,0));
            var saved=characters.SaveCharacters();
            Check(saved.friendlyAnimalStates.Count==2&&saved.friendlyAnimalStates.Find(x=>x.animalId=="animal").position[0]==8f,"friendly animals save identity and position");
            var formatter=new BinaryFormatter();
            using(var stream=new MemoryStream())
            {
                formatter.Serialize(stream,saved);stream.Position=0;saved=(CharactersState)formatter.Deserialize(stream);
                Check(saved.friendlyAnimalStates.Count==2,"friendly positions survive BinaryFormatter roundtrip");
            }
            UnityEngine.Object.DestroyImmediate(rig.root);
            rig=CreateRig(characters.transform,quest,"animal");characters.Init();
            characters.LoadCharactersData(new LevelState{characterStates=saved});
            Check(Vector3.Distance(rig.root.transform.position,new Vector3(8,0,0))<0.1f,"friendly animal position restores through CharactersManager");
            Check(!rig.manager.IsFollowing&&rig.follower.CanInteract()&&!BaseCharacterFollower.HasActiveFollowers,"loading does not restore following; E is available at saved position");
            using(var stream=new MemoryStream())
            {
                formatter.Serialize(stream,new LegacyCharactersState());stream.Position=0;formatter.Binder=new LegacyBinder();
                var legacy=(CharactersState)formatter.Deserialize(stream);
                Check(legacy.friendlyAnimalStates==null,"old saves deserialize without friendly animal positions");
                characters.LoadCharactersData(new LevelState{characterStates=legacy});
                Check(rig.follower.CanInteract(),"loading legacy save tolerates missing friendly animal states");
            }

            rig.follower.Interact(picker);
            rig.agent.Warp(new Vector3(7f,0f,0f));
            lifecycle.PlayerDied?.Invoke();
            var deathSave=characters.SaveCharacters();
            UnityEngine.Object.DestroyImmediate(rig.root);
            rig=CreateRig(characters.transform,quest,"animal");
            characters.Init();
            characters.LoadCharactersData(new LevelState{characterStates=deathSave});
            lifecycle.Respawned?.Invoke();
            Check(rig.root.transform.position.sqrMagnitude<0.1f&&rig.follower.CanInteract(),"scene reload after death restores companion at reset position");
            Check(!rig.manager.PendingRespawnPosition.HasValue&&!BaseCharacterFollower.HasActiveFollowers,"reloaded companion has no stale death subscription or pending reset");
            var arrivalObject=New("Arrival");arrivalObject.transform.position=new Vector3(15,0,0);arrivalObject.AddComponent<BoxCollider>().isTrigger=true;
            var arrival=arrivalObject.AddComponent<QuestFollowerArrivalTrigger>();Set(arrival,"targetQuest",quest);
            Check(arrivalObject.GetComponent<Rigidbody>().isKinematic,"arrival trigger retains configured kinematic body");
            var finalPoint=New("Final destination");finalPoint.transform.position=new Vector3(8,0,8);
            Set(arrival,"followerFinalDestination",finalPoint.transform);
            int completedEvents=0;GlobalQuestManager.QuestCompleted+=value=>completedEvents++;
            rig.root.GetComponent<BoxCollider>().enabled=false;
            var childCollider=New("Child interaction collider");childCollider.transform.SetParent(rig.root.transform,false);childCollider.AddComponent<BoxCollider>();
            rig.agent.Warp(arrivalObject.transform.position);StepPhysics();
            Check(!quests.IsQuestCompleted(quest),"entering arrival area before interaction does not complete quest");
            rig.follower.Interact(picker);
            rig.manager.enabled=false;StepPhysics();
            Check(!quests.IsQuestCompleted(quest),"arrival does not complete a disabled follower");
            rig.manager.enabled=true;StepPhysics();
            Check(rig.manager.IsDelivered&&quests.IsQuestCompleted(quest)&&!BaseCharacterFollower.HasActiveFollowers,"real trigger stops escort and completes quest");
            Check(quests.IsQuestCompleted(quest),"starting escort inside trigger is handled through child collider stay");
            Check(completedEvents==1,"arrival publishes one quest completion event for UI");
            Repath(rig);motorUpdate.Invoke(rig.root.GetComponent<AnimalMotor>(),null);
            Check(rig.follow.IsMovingToFinalDestination&&rig.agent.hasPath&&!rig.root.GetComponent<AnimalMotor>().IsSprinting,"animal walks toward final destination after detaching");
            Check(Vector3.Distance(rig.agent.destination,finalPoint.transform.position)<1f,"route targets final destination rather than player");
            Check(Mathf.Approximately(rig.agent.speed,1f),"final approach uses walking speed");
            rig.manager.enabled=false;rig.manager.enabled=true;Repath(rig);
            Check(rig.follow.IsMovingToFinalDestination&&rig.agent.hasPath,"final approach resumes after disable and enable");
            rig.agent.Warp(finalPoint.transform.position+Vector3.right*0.5f);Repath(rig);
            Check(!rig.follow.IsMovingToFinalDestination&&!rig.agent.hasPath,"reaching final destination switches to stationary idle");
            Check(completedEvents==1,"reaching final point does not publish duplicate completion");
            Check(!rig.follower.CanInteract(),"completed quest disables repeated escort");
            lifecycle.PlayerDied?.Invoke();
            Check(rig.manager.IsDelivered&&Vector3.Distance(rig.root.transform.position,finalPoint.transform.position)<1f,"death preserves delivered animal during current session");
            var edgeQuest=ScriptableObject.CreateInstance<QuestSO>();edgeQuest.id="edge";
            var edge=CreateRig(characters.transform,edgeQuest,"edge");edge.locator.Init();
            edge.follower.Interact(picker);
            Set(edge.follow,"finalArrivalDistance",0.1f);
            var closeGoal=New("Close goal");closeGoal.transform.position=edge.root.transform.position+Vector3.right*0.5f;
            edge.manager.CompleteFollowing(closeGoal.transform);Repath(edge);
            Check(edge.manager.IsDelivered&&!edge.follow.IsMovingToFinalDestination,"final radius below agent stopping distance does not stall");

            var lost=CreateRig(characters.transform,edgeQuest,"lost");lost.locator.Init();lost.follower.Interact(picker);
            var lostGoal=New("Deleted goal");lostGoal.transform.position=new Vector3(12,0,10);
            lost.manager.CompleteFollowing(lostGoal.transform);UnityEngine.Object.DestroyImmediate(lostGoal);Repath(lost);
            Check(!lost.follow.IsMovingToFinalDestination&&!lost.agent.hasPath,"deleted final target safely transitions to idle");

            var blocked=CreateRig(characters.transform,edgeQuest,"blocked");blocked.locator.Init();blocked.agent.Warp(new Vector3(-6.8f,0,35f));
            blocked.follower.Interact(picker);Set(blocked.follow,"finalArrivalDistance",3f);
            var blockedGoal=New("Blocked goal");blockedGoal.transform.position=new Vector3(-4.5f,0,35f);
            blocked.manager.CompleteFollowing(blockedGoal.transform);Repath(blocked);
            Check(blocked.follow.IsMovingToFinalDestination&&!blocked.agent.hasPath,"nearby destination across disconnected NavMesh is not falsely marked reached");
            blockedGoal.transform.position=new Vector3(-8f,0,35f);Repath(blocked);
            Check(!blocked.follow.IsMovingToFinalDestination,"waiting final approach completes once target is reachable");
        }
        catch(Exception ex){results.Add("FAIL "+ex);exitCode=1;}
        finally
        {
            foreach(var obj in objects)if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);
            if(meshInstance.valid)meshInstance.Remove();
            File.WriteAllLines(Path.GetFullPath(Path.Combine(Application.dataPath,"../../Results.txt")),results);
            Debug.Log(string.Join(Environment.NewLine,results));EditorApplication.Exit(exitCode);
        }
    }
}