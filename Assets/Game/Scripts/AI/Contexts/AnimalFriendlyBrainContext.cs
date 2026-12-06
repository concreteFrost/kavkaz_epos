using UnityEngine;

public class AnimalFriendlyBrainContext
{
    public AnimalAnimatorController animatorController;
    public AnimalMotor motor { get; }
    public Vector3 homePosition { get; }
    public AgentController agentController;

    public CharacterAudioManager audioController;

    /// <summary>Сохраняет мотор и исходную позицию, общие для состояний одного животного.</summary>
    public AnimalFriendlyBrainContext(AnimalMotor motor, Vector3 homePosition, AnimalAnimatorController animatorController, CharacterAudioManager audioController, AgentController agentController)
    {
        this.motor = motor;
        this.agentController = agentController;
        this.homePosition = homePosition;
        this.animatorController = animatorController;
        this.audioController = audioController;
    }
}
