using UnityEngine;

public interface IAIState
{
    MonoBehaviour Component { get; }
    void Enter();
    AIStateResult Run();
    void Exit();
    void ForceExit();
}
