using UnityEngine;

public sealed class AnimalBrainContext
{
    public AnimalAnimatorController animatorController;
    public AnimalMotor motor { get; }
    public Vector3 homePosition { get; }

    public CharacterAudioManager audioController;

    /// <summary>Сохраняет мотор и исходную позицию, общие для состояний одного животного.</summary>
    public AnimalBrainContext(AnimalMotor motor, Vector3 homePosition, AnimalAnimatorController animatorController, CharacterAudioManager audioController)
    {
        this.motor = motor;
        this.homePosition = homePosition;
        this.animatorController = animatorController;
        this.audioController = audioController;
    }
}
