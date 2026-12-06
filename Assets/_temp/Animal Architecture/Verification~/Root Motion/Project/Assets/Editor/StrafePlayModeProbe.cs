using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class StrafePlayModeProbe
{
    private const string Pending = "StrafePlayModeProbe.Pending";
    static StrafePlayModeProbe() { EditorApplication.playModeStateChanged += OnState; }
    public static void Run() { SessionState.SetBool(Pending,true); EditorApplication.EnterPlaymode(); }
    private static void OnState(PlayModeStateChange state)
    {
        if (state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Pending,false))return;
        SessionState.SetBool(Pending,false);
        var probe=new GameObject("Strafe Probe").AddComponent<StrafeRuntimeProbe>();
        probe.model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SK_Wolf.FBX");
        probe.controller=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Wolf_OverrideController.overrideController");
        probe.jump=AssetDatabase.LoadAllAssetsAtPath("Assets/Wolf@JumpBite_RM.FBX").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
        probe.complete=(result,success)=>{File.WriteAllText("../StrafePlayModeResults.txt",result);EditorApplication.Exit(success?0:1);};
    }
}
