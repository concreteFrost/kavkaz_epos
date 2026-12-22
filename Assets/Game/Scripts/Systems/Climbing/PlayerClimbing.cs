using UnityEngine;

public class PlayerClimbing : MonoBehaviour, IClimber
{
    public ClimbDetector climbDetector;
    private PlayerMotor motor;
    private PlayerActionGuards actionGuards;
    private PlayerAnimatorController animatorController;

    #region Climbing
    public bool IsClimbing { get; set; }

    public void Init(PlayerMotor motor, PlayerActionGuards actionGuards, PlayerAnimatorController animatorController)
    {
       
        this.motor = motor;
        this.actionGuards = actionGuards;
        this.animatorController = animatorController;
       
    }

    public void TryToClimb()
    {
        if (climbDetector.TryGetClimbable(out var surface, out var hit))
        {

            //var allowedVector1= new Vector3(0,0,1);
            //var allowedVector2 = new Vector3(0,0,-1);

            //if (hit.normal != allowedVector1 && hit.normal != allowedVector2)
            //    return;

            Vector3 localNormal = hit.transform.InverseTransformDirection(hit.normal);

            if (Mathf.Abs(Vector3.Dot(localNormal, Vector3.forward)) < 0.99f)
                return;

            EnterClimb(hit.normal);
        }
    }

    public void EnterClimb(Vector3 normal)
    {
        actionGuards.SetMode(PlayerMode.Climbing);
        animatorController.PlayClipCrossFade(AnimatorParameters.climbUpClip);
        IsClimbing = true;
        motor.AttachTo(normal);
    }

    /// <summary>Вызывается каждый кадр, пока играет любая анимация карабканья.</summary>
    public void UpdateClimb() => animatorController.SetArmedLayerWeight(0f);

    public void ExitClimb()
    {

        IsClimbing = false;
        animatorController.SetArmedLayerWeight(1f);
        motor.Detach();
        actionGuards.SetMode(PlayerMode.Locomotion);
    }

    #endregion
}