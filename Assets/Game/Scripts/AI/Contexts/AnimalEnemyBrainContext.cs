using UnityEngine;

public class AnimalEnemyBrainContext : EnemyStateContext
{
    public ISpecialActionAnimator animatorController;
    public override ISpecialActionAnimator SpecialActionAnimator => animatorController;
    public IMeleeCombat combat;
    public override IMeleeCombat Combat => combat;
    public IAIMovement motor { get; }
    public override IAIMovement Motor => motor;

    /// <summary>Сохраняет мотор и исходную позицию, общие для состояний одного животного.</summary>
    public AnimalEnemyBrainContext(
        AnimalMotor motor,
        Vector3 homePosition,
        AnimalAnimatorController animatorController,
        CharacterAudioManager audioController,
        EnemyFOVController fovController,
        AgentController agentController,
        EnemyNotifierManager notifierManager,
        EnemyStateTracker stateTracker,
        IDamagable damageController = null,
        IMeleeCombat combat = null
        )
    {
        this.motor = motor;
        this.combat = combat;
        permamentPosition = homePosition;
        permamentForward = motor.transform.forward;
        self = motor.transform;
        this.animatorController = animatorController;
        this.audioManager = audioController;
        fov = fovController;
        this.agentController = agentController;
        this.notifierManager = notifierManager;
        this.stateTracker = stateTracker;
        this.damageController = damageController;
    }
}
