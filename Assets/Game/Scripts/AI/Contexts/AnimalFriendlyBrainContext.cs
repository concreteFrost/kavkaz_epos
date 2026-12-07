using UnityEngine;

public class AnimalFriendlyBrainContext : BaseAIContext, IFriendlyIdleContext, IFriendlyPatrolContext
{
    public ISpecialActionAnimator animatorController { get; }
    public IAIMovement motor { get; }
    public Vector3 homePosition { get; }
    public IAINavigation agentController { get; }

    public ICharacterAudio audioController { get; }

    /// <summary>Сохраняет мотор и исходную позицию, общие для состояний одного животного.</summary>
    public AnimalFriendlyBrainContext(AnimalMotor motor, Vector3 homePosition, AnimalAnimatorController animatorController, CharacterAudioManager audioController, AgentController agentController)
    {
        this.motor = motor;
        self = motor.transform;
        this.agentController = agentController;
        this.homePosition = homePosition;
        this.animatorController = animatorController;
        this.audioController = audioController;
    }
}
