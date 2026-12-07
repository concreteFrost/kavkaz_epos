using UnityEngine;

public class EnemyInterruptionState : BaseContextState<EnemyBrainContext, IInterruptionContext>
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private EnemyIdleHandler idleHandler;
    private ICombatMovement motor;
    private IEnemyPerception fov;
    private IEnemyNotifier notifierManager;
    private ICharacterAnimator anim;

    float currInterruptionTimer = 0;
    float interruptionMaxTimer = 5f;
    public override void Enter()
    {
        motor = context.motor;
        fov = context.fov;
        notifierManager = context.notifierManager;
        idleHandler = context.IdleHandler;

        // в idle всегда гарантированно гасим любое предыдущее движение
        motor.StopMovement();
        motor.ResetSprint();

        // сбрасываем цель — idle не удерживает агрессию
        fov.ResetLockedTarget();
        motor.ResetLockTarget();

        anim = context.AnimatorController;


       motor.IsTurning = true;
       anim.PlayClipCrossFade(AnimatorParameters.lookAroundState, 0, 0);

    }

    public override AIStateResult Run()
    {
        currInterruptionTimer+= Time.deltaTime; 

        if (fov.currentTarget != null)
        {

            notifierManager.Notify(fov.currentTarget);
            return AIStateResult.Chase;
        }

        // ищем потенциальные цели
        fov.CheckTargets();


        if(currInterruptionTimer >= interruptionMaxTimer)
        {
            anim.SetBool(AnimatorParameters.IsTurning, false);
            return AIStateResult.Idle;
        }

        return AIStateResult.None;
    }

    public override void Exit()
    {
        idleHandler.ResetIdleState();
        motor.IsTurning = false;
        currInterruptionTimer = 0f;
    }
}
