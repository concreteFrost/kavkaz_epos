using UnityEditor;
public static class StartAreaHitVerification {
 public static void Run() {
  Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
  VerifyAreaHitEditor.Run();
 }
}
