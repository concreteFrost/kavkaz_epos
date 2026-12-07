using UnityEngine;

public class AnimalSpecialActionBehaviour : StateMachineBehaviour
{
    ISpecialActionAnimator animatorController;
    ICharacterMovement motor;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animatorController = animator.GetComponentInChildren<ISpecialActionAnimator>();
        motor = animator.GetComponent<ICharacterMovement>();
        animatorController.IsSpecialActionInProgress = true;
        motor.StopMove = true;
        motor.StopMovement();
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // Выход другого анимационного состояния может сбросить общий флаг движения.
        if (!motor.StopMove)
            motor.StopMove = true;
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animatorController.IsSpecialActionInProgress = false;
        motor.StopMove = false;
    }

}
