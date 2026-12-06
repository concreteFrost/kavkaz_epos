using UnityEngine;

public class AnimalAttackBehaviour : StateMachineBehaviour
{
    private AnimalCombatController combat;
    private AnimalMotor motor;
    private CharacterStatsController stats;
    private IDamagable damageController;
    private CharacterAudioManager audioManager;
    private WeaponAttack attack;
    private bool hitStarted;
    private bool hitFinished;
    private bool audioPlayed;
    private bool attackCancelled;
    private bool powerAttack;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        combat = animator.GetComponent<AnimalCombatController>();
        motor = animator.GetComponent<AnimalMotor>();
        stats = animator.GetComponentInChildren<CharacterStatsController>();
        damageController = animator.GetComponentInChildren<IDamagable>();
        audioManager = animator.GetComponent<CharacterAudioManager>();
        attack = combat.CurrentAttack;
        powerAttack = combat.IsPowerAttack;
        hitStarted = false;
        hitFinished = false;
        audioPlayed = false;
        attackCancelled = false;

        animator.applyRootMotion = true;
        motor.StopMovement();
        motor.StopMove = true;
        motor.BlockRotation = true;
        motor.SetAttackMotion(animator, true);

        if (attack != null)
            stats.Stamina.ChangeCurrent(attack.staminaPenalty, OperationType.Negative);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (attackCancelled) return;
        if (IsAttackInterrupted() || !combat.IsAttacking)
        {
            attackCancelled = true;
            combat.ForceAttackCancel();
            return;
        }
        if (attack == null) return;

        float time = stateInfo.normalizedTime;
        if (!audioPlayed && time >= attack.animationInfo.audioStartTime)
        {
            audioPlayed = true;
            if (combat.ShouldPlayAttackAudio && audioManager != null)
            {
                if (powerAttack) audioManager.PlayPowerAttack();
                else audioManager.PlayAttack();
            }
        }
        if (!hitStarted && time >= attack.animationInfo.hitStartFrame)
        {
            hitStarted = true;
            combat.BeginHit();
        }
        if (hitStarted && !hitFinished && time >= attack.animationInfo.hitEndFrame)
        {
            hitFinished = true;
            combat.EndHit();
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.speed = 1f;
        animator.applyRootMotion = false;
        motor.StopMove = false;
        motor.BlockRotation = false;
        motor.SetAttackMotion(null, false);
        combat.EndHit();
        // Пустое состояние этого слоя не должно удерживать последнюю позу атаки поверх движения.
        animator.SetLayerWeight(layerIndex, 0f);

        if (attackCancelled || IsAttackInterrupted())
            combat.ForceAttackCancel();
        else
            combat.EndAttack();
    }

    private bool IsAttackInterrupted() =>
        damageController.IsDamaged || damageController.IsKnockedOut || damageController.IsDead;
}
