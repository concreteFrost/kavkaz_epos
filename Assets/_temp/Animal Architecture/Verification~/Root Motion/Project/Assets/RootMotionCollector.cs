using UnityEngine;
using UnityEngine.AI;

[ExecuteAlways]
public class RootMotionCollector : MonoBehaviour
{
    public Animator animator;
    public NavMeshAgent agent;
    public Vector3 delta;
    public int frames;

    private void OnAnimatorMove()
    {
        delta += animator.deltaPosition;
        frames++;
        if (agent != null) agent.Move(animator.deltaPosition);
    }
}
