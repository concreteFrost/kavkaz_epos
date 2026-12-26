using UnityEngine;

public class AnimalLifecycle : CharacterLifecycle
{
    private IBrain brain;
    private AnimalMotor motor;
    private AgentController agentController;
    private AnimalAnimatorController animatorController;
    private AnimalDamageController damageController;
    private EnemyFOVController fovController;

    private PointsEmitter pointsEmitter;
    private CharacterLootDistributer distributer;

    public void Init(AnimalDamageController damageController,
    CharacterStatsController statsController,
    CharacterStatsModifier statsModifier,
    CharacterAudioManager audioManager,
    PointsEmitter pointsEmitter,
    CharacterLootDistributer distributer,
    IBrain brain,
    AnimalMotor motor,
    AgentController agentController,
    AnimalAnimatorController animatorController,
    Transform self,
    EnemyFOVController fovController = null)
    {
        BaseInit(statsController, statsModifier, audioManager, damageController, self.position, self);
        this.damageController = damageController;
        this.brain = brain;
        this.motor = motor;
        this.pointsEmitter = pointsEmitter;
        this.distributer = distributer;
        this.agentController = agentController;
        this.animatorController = animatorController;
        this.fovController = fovController;
    }

    public override void Die()
    {
        if (damagable.IsDead) return;

        PerformDeath();
        if (pointsEmitter != null) pointsEmitter.DropPoints(statsController);
        distributer.HandleLootGenerate(damagable.GetOrigin().transform.position);
    }

    public void PerformDeath()
    {
        if (damagable.IsDead) return;

        damagable.IsDead = true;
        damageController.ResetDamageReaction();
        damageController.DamageCollider().enabled = false;
        brain.ForceStop();
        motor.StopMovement();
        motor.ResetLockTarget();
        motor.ResetSprint();
        agentController.DisableAgent();
        if (fovController != null)
            fovController.ResetLockedTarget();
        statsModifier.ClearAllStats();
        audioManager.PlayDeath();
        animatorController.PlayDeath();
        NotifyAlive(false);
    }

    public override void Respawn(Vector3 pos)
    {
        brain.ForceStop();
        agentController.DisableAgent();
        SetStartingPosition(pos);
        ResetPosition();

        damageController.ResetDamageReaction();
        damageController.DamageCollider().enabled = true;
        damagable.IsDead = false;
        damagable.IsKnockedOut = false;
        motor.StopMove = false;
        motor.BlockRotation = false;
        motor.ResetLockTarget();
        motor.ResetSprint();
        statsModifier.ClearAllStats();
        statsController.ResetAllStats();

        if (fovController != null)
            fovController.ResetLockedTarget();
        animatorController.Animator().Rebind();
        animatorController.isSpecialActionInProgress = false;
        agentController.EnableAgent();
        brain.SetInitialState();
        NotifyAlive(true);
    }
}
