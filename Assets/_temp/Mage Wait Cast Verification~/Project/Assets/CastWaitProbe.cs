using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

public class CastWaitProbe : MonoBehaviour
{
    private EnemyMageWaitState state;
    private EnemyBrainContext context;
    private FakeEmitter emitter;
    private static readonly FieldInfo CastField = typeof(EnemyMageWaitState).GetField("castCoroutine", BindingFlags.NonPublic | BindingFlags.Instance);

    [RuntimeInitializeOnLoadMethod]
    private static void Boot() => new GameObject("Cast verification").AddComponent<CastWaitProbe>();

    private IEnumerator Start()
    {
        var tests = Verify();
        while (true)
        {
            bool more;
            try { more = tests.MoveNext(); }
            catch (Exception error) { Finish(error.ToString(), 1); yield break; }
            if (!more) break;
            yield return tests.Current;
        }
        Finish("PASS: rejected cast recovers and retries; running cast blocks decisions; completed cast resumes chase; exit cancels cast; reentry works; target loss exits to idle.", 0);
    }

    private IEnumerator Verify()
    {
        state = new GameObject("Mage wait").AddComponent<EnemyMageWaitState>();
        context = new EnemyBrainContext { self = state.transform };
        ((FakePerception)context.fov).currentTarget = new FakeTarget { origin = new GameObject("Target").transform };
        emitter = (FakeEmitter)context.emitter;
        state.Init(context);
        state.Enter();

        emitter.Reject = true;
        state.Run();
        Check(CastField.GetValue(state) != null, "Rejected cast completed before its coroutine handle was assigned");
        yield return null;
        yield return null;
        Check(CastField.GetValue(state) == null, "Rejected cast left a stale coroutine handle");
        Check(context.WaitHandler.CompletedCasts == 1, "Rejected cast did not reset the attack timer exactly once");
        state.Run();
        Check(emitter.Starts == 2, "Rejected cast prevented another attempt");
        yield return null;
        yield return null;

        emitter.Reject = false;
        state.Run();
        Check(emitter.IsEmitting, "Valid cast did not start");
        NavAgentUtils.Reachable = true;
        yield return null;
        Check(state.Run() == AIStateResult.None && emitter.Starts == 3, "Running cast allowed a transition or duplicate cast");
        emitter.EndEmit();
        yield return null;
        yield return null;
        Check(CastField.GetValue(state) == null && state.Run() == AIStateResult.Chase, "Completed cast did not resume chase");

        NavAgentUtils.Reachable = false;
        state.Run();
        state.Exit();
        Check(!emitter.IsEmitting && CastField.GetValue(state) == null, "Exit did not cancel cast");
        int completed = context.WaitHandler.CompletedCasts;
        yield return null;
        yield return null;
        Check(context.WaitHandler.CompletedCasts == completed, "Cancelled coroutine executed its completion callback");
        state.Enter();
        state.Run();
        Check(emitter.IsEmitting && CastField.GetValue(state) != null, "Reentry did not start another cast");
        ((FakePerception)context.fov).currentTarget = null;
        Check(state.Run() == AIStateResult.Idle, "Target loss did not return idle");
        state.Exit();
        Check(!emitter.IsEmitting && CastField.GetValue(state) == null, "Target loss cleanup failed");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
    private static void Finish(string message, int code)
    {
        File.WriteAllText("../result.txt", message);
        UnityEditor.EditorApplication.Exit(code);
    }
}
