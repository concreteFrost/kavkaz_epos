using UnityEngine;

/// <summary>Общий жизненный цикл анимации удара. Исполнение попадания и звука принадлежит боевому контроллеру.</summary>
public abstract class BaseAttackBehaviour : StateMachineBehaviour
{
    private const float ATTACK_CANCLET_START_TIME = 0.4f;
    private IAttackAnimationActions combat;
    private ICharacterMovement motor;
    private IRootMotionMovement rootMotion;
    private IAnimationLayerController layerController;
    private IDamagable damage;
    private IPushable pushable;
    private WeaponAttack attack;
    private bool hitStarted;
    private bool hitFinished;
    private bool audioPlayed;
    private bool attackCancelled;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        combat = animator.GetComponentInChildren<IAttackAnimationActions>();
        motor = animator.GetComponent<ICharacterMovement>();
        rootMotion = animator.GetComponent<IRootMotionMovement>();
        layerController = animator.GetComponentInChildren<IAnimationLayerController>();
        damage = animator.GetComponentInChildren<IDamagable>();
        pushable = animator.GetComponentInChildren<IPushable>();
        attack = combat.CurrentAttack;
        hitStarted = false;
        hitFinished = false;
        audioPlayed = false;
        attackCancelled = false;
        combat.CanCancelAttack = false;
        if (attack != null)
            animator.GetComponentInChildren<IAnimationStats>().SpendStamina(AttackComboFormula.GetStaminaCost(combat.IsPowerAttack));
        animator.applyRootMotion = true;
        motor.BlockRotation = true;
        motor.StopMove = true;
        rootMotion?.SetAttackMotion(animator, true);
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (attackCancelled) return;
        if (IsInterrupted() || !combat.IsAttacking)
        {
            attackCancelled = true;
            combat.ForceAttackCancel();
            return;
        }
        if (!animator.applyRootMotion) animator.applyRootMotion = true;
        if (attack == null) return;
        float time = stateInfo.normalizedTime;
        combat.CanCancelAttack = time >= ATTACK_CANCLET_START_TIME;
        if (!audioPlayed && time >= attack.animationInfo.audioStartTime)
        {
            audioPlayed = true;
            if (combat.ShouldPlayAttackAudio || !attack.overrideAudioEvent.IsNull) combat.PlayAttackSound();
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

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        combat.CanCancelAttack = false;
        animator.speed = 1f;
        motor.StopMove = false;
        motor.BlockRotation = false;
        combat.EndHit();
        animator.applyRootMotion = false;
        rootMotion?.SetAttackMotion(null, false);
        layerController?.FinishLayer(layerIndex);
        damage.CanPlayDamagedAnimation = true;
        if (attackCancelled || IsInterrupted()) combat.ForceAttackCancel();
        else combat.EndAttack();
    }

    private bool IsInterrupted() => damage.IsDamaged || damage.IsKnockedOut || damage.IsDead ||
        (pushable != null && pushable.IsPushed);
}
