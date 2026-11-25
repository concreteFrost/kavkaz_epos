using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Собирает длительность кадров и счётчики по команде редактора для диагностики подёргиваний.
/// </summary>
internal static class StutterCapture
{
    private const int Capacity = 32768;
    private const double Duration = 45;
    private const string MenuPath = "Tools/Diagnostics/Capture Frame Timings";
    private const double SlowFrameMs = 25;
    private const int MaximumDetailedFrames = 24;
    private static readonly List<ProfilerRecorder> recorders = new List<ProfilerRecorder>();
    private static readonly List<string> names = new List<string>();
    private static readonly List<string> units = new List<string>();
    private static readonly List<Row> rows = new List<Row>(Capacity);
    private static Row[] rowPool;
    private static double started;
    private static double previousTick;
    private static int lastFrame = -1;
    private static bool running;
    private static bool previousProfiling;
    private static bool previousEngineProfiling;
    private static bool previousCpuArea;
    private static bool previousProfileEditor;
    private static int previousDetailedFrame;
    private static readonly List<ThreadFrame> slowFrames = new List<ThreadFrame>();

    [Serializable] private sealed class Sample
    {
        public string name;
        public double ms;
        public int children;
    }

    [Serializable] private sealed class ThreadFrame
    {
        public int unityFrame;
        public int profilerFrame;
        public string thread;
        public Sample[] samples;
    }

    [Serializable] private sealed class Row
    {
        public int frame;
        public float frameMs;
        public double editorTickMs;
        public bool focused;
        public long[] values;
    }

    [Serializable] private sealed class Capture
    {
        public string reason;
        public string scene;
        public string gpu;
        public int screenWidth;
        public int screenHeight;
        public int vSync;
        public int targetFps;
        public string[] markers;
        public string[] units;
        public Row[] frames;
        public string[] behaviours;
        public ThreadFrame[] slowFrames;
        public int profilerFirstFrame;
        public int profilerLastFrame;
        public string profilerConnection;
        public bool profileEditor;
    }

    static StutterCapture()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingPlayMode) Finish("play stopped");
        };
        AssemblyReloadEvents.beforeAssemblyReload += () => Finish("assembly reload");
    }

    private static bool Wanted(string name)
    {
        return name == "Main Thread" || name == "Render Thread" || name == "PlayerLoop" || name == "EditorLoop"
            || name == "GC Allocated In Frame" || name == "GC.Collect" || name == "GC.Incremental.Collect"
            || name == "GPU Frame Time" || name == "Draw Calls Count" || name == "Triangles Count" || name == "Batches Count"
            || name == "Gfx.WaitForPresentOnGfxThread" || name == "WaitForTargetFPS" || name == "Physics.Simulate"
            || name == "BehaviourUpdate" || name == "BehaviourLateUpdate" || name == "SceneView.OnGUI"
            || name.Contains("ScriptRunBehaviour") || name.Contains("TC_Generate") || name.Contains("TC_NodeWindow")
            || name.Contains("Shader.Compile") || name.Contains("Canvas.BuildBatch") || name.Contains("TerrainCameraCutout");
    }

    [MenuItem(MenuPath)]
    private static void Begin()
    {
        if (running || !EditorApplication.isPlaying) return;
        names.Clear();
        units.Clear();
        lastFrame = -1;
        previousDetailedFrame = -1;
        slowFrames.Clear();
        var handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(handles);
        foreach (ProfilerRecorderHandle handle in handles)
        {
            ProfilerRecorderDescription description = ProfilerRecorderHandle.GetDescription(handle);
            if (!Wanted(description.Name)) continue;
            ProfilerRecorder recorder = ProfilerRecorder.StartNew(description.Category, description.Name, Capacity);
            if (!recorder.Valid) { recorder.Dispose(); continue; }
            recorders.Add(recorder);
            names.Add(description.Name);
            units.Add(description.UnitType.ToString());
        }
        rows.Clear();
        rowPool = new Row[Capacity];
        for (int i = 0; i < rowPool.Length; i++) rowPool[i] = new Row { values = new long[recorders.Count] };
        previousEngineProfiling = UnityEngine.Profiling.Profiler.enabled;
        previousProfiling = UnityEditorInternal.ProfilerDriver.enabled;
        previousCpuArea = UnityEditorInternal.ProfilerDriver.IsAreaEnabled(UnityEngine.Profiling.ProfilerArea.CPU);
        previousProfileEditor = UnityEditorInternal.ProfilerDriver.profileEditor;
        UnityEditorInternal.ProfilerDriver.profileEditor = true;
        UnityEditorInternal.ProfilerDriver.SetAreaEnabled(UnityEngine.Profiling.ProfilerArea.CPU, true);
        UnityEditorInternal.ProfilerDriver.enabled = true;
        UnityEngine.Profiling.Profiler.enabled = true;
        started = previousTick = EditorApplication.timeSinceStartup;
        running = true;
        EditorApplication.update += Tick;
        Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "KavkazStutterCapture"));
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "KavkazStutterCapture", "recording.status"),
            "Started " + DateTime.UtcNow.ToString("O") + "; editor=" + UnityEditorInternal.ProfilerDriver.profileEditor + "; fps=" + Application.targetFrameRate);
    }

    [MenuItem(MenuPath, true)]
    private static bool CanBegin() => EditorApplication.isPlaying && !running;

    private static void Tick()
    {
        if (!running) return;
        double now = EditorApplication.timeSinceStartup;
        if (EditorApplication.isPlaying && !EditorApplication.isPaused && Time.frameCount != lastFrame)
        {
            lastFrame = Time.frameCount;
            Row row = rowPool[rows.Count];
            for (int i = 0; i < recorders.Count; i++) row.values[i] = recorders[i].LastValue;
            row.frame = lastFrame;
            row.frameMs = Time.unscaledDeltaTime * 1000f;
            row.editorTickMs = (now - previousTick) * 1000;
            row.focused = Application.isFocused;
            rows.Add(row);
            if (row.frameMs > SlowFrameMs && now - started > 2 && row.frame - previousDetailedFrame > 10 && slowFrames.Count < MaximumDetailedFrames)
                CaptureCpuFrames(row.frame);
        }
        previousTick = now;
        if (now - started >= Duration || rows.Count >= Capacity) Finish("capture completed");
    }

    private static void CaptureCpuFrames(int unityFrame)
    {
        previousDetailedFrame = unityFrame;
        int last = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
        for (int frame = Math.Max(UnityEditorInternal.ProfilerDriver.firstFrameIndex, last - 1); frame <= last; frame++)
        {
            for (int thread = 0; thread < 64; thread++)
            {
                using (var view = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(frame, thread))
                {
                    if (!view.valid) break;
                    if (view.threadName != "Main Thread" && !view.threadName.Contains("Render")) continue;
                    var samples = new List<Sample>();
                    for (int sample = 0; sample < view.sampleCount; sample++)
                    {
                        double ms = view.GetSampleTimeMs(sample);
                        if (ms < 2) continue;
                        samples.Add(new Sample { name = view.GetSampleName(sample), ms = ms, children = view.GetSampleChildrenCount(sample) });
                    }
                    samples.Sort((a, b) => b.ms.CompareTo(a.ms));
                    if (samples.Count > 40) samples.RemoveRange(40, samples.Count - 40);
                    slowFrames.Add(new ThreadFrame { unityFrame = unityFrame, profilerFrame = frame, thread = view.threadName, samples = samples.ToArray() });
                }
            }
        }
    }

    private static void Finish(string reason)
    {
        if (!running) return;
        running = false;
        EditorApplication.update -= Tick;
        foreach (ProfilerRecorder recorder in recorders) recorder.Dispose();
        recorders.Clear();
        int profilerFirst = UnityEditorInternal.ProfilerDriver.firstFrameIndex;
        int profilerLast = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
        string connection = UnityEditorInternal.ProfilerDriver.GetConnectionIdentifier(UnityEditorInternal.ProfilerDriver.connectedProfiler);
        bool editorProfile = UnityEditorInternal.ProfilerDriver.profileEditor;
        UnityEditorInternal.ProfilerDriver.enabled = previousProfiling;
        UnityEditorInternal.ProfilerDriver.profileEditor = previousProfileEditor;
        UnityEditorInternal.ProfilerDriver.SetAreaEnabled(UnityEngine.Profiling.ProfilerArea.CPU, previousCpuArea);
        UnityEngine.Profiling.Profiler.enabled = previousEngineProfiling;
        var behaviours = new Dictionary<string, int>();
        foreach (MonoBehaviour behaviour in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (behaviour == null || !behaviour.isActiveAndEnabled || !behaviour.gameObject.scene.IsValid() || !behaviour.gameObject.scene.isLoaded) continue;
            string name = behaviour.GetType().FullName;
            behaviours.TryGetValue(name, out int count);
            behaviours[name] = count + 1;
        }
        var descriptions = new List<string>();
        foreach (var pair in behaviours) descriptions.Add(pair.Key + ": " + pair.Value);
        descriptions.Sort();
        var capture = new Capture
        {
            reason = reason,
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
            gpu = SystemInfo.graphicsDeviceName,
            screenWidth = Screen.width,
            screenHeight = Screen.height,
            vSync = QualitySettings.vSyncCount,
            targetFps = Application.targetFrameRate,
            markers = names.ToArray(),
            units = units.ToArray(),
            frames = rows.ToArray(),
            behaviours = descriptions.ToArray(),
            slowFrames = slowFrames.ToArray(),
            profilerFirstFrame = profilerFirst,
            profilerLastFrame = profilerLast,
            profilerConnection = connection,
            profileEditor = editorProfile
        };
        string folder = Path.Combine(Path.GetTempPath(), "KavkazStutterCapture");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "latest.json"), JsonUtility.ToJson(capture));
        File.WriteAllText(Path.Combine(folder, "recording.status"), "Finished " + DateTime.UtcNow.ToString("O"));
    }
}
