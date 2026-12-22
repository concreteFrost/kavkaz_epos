using UnityEngine;

public class ClimbingBehaviour : StateMachineBehaviour
{

    IClimber climber;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        climber = animator.GetComponentInChildren<IClimber>();  
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // Выход из Climb_Up вызывает ExitClimb уже во время Climb_To_Stand, поэтому обновляем каждый кадр.
        climber.UpdateClimb();

        //включаем root motion с задержкой
        if (stateInfo.normalizedTime > 0.15f)
        {
            animator.applyRootMotion = true;
        }
    }
    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {

        animator.applyRootMotion = false;
        climber.ExitClimb();
    }

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
