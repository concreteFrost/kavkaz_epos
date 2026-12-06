using System.Collections;
using UnityEngine;

public class EnemyBalistaIdleState : BaseContextState<EnemyStateContext, IBallistaIdleContext>
{
    private EnemyIdleHandler idleHandler;
    private EnemyCombatHandler combatHandler;
    private IAIMovement motor;
    private IEnemyPerception fov;

    public MonoBehaviour catapult;
    private IArtilleryCombat artillery;

    Coroutine rotateCoroutine;

    public override void Enter()
    {
        artillery = catapult != null ? catapult.GetComponent<IArtilleryCombat>() : null;
        motor = context.Motor;
        fov = context.fov;
        idleHandler = context.IdleHandler;

        combatHandler = context.CombatHandler;


        // в idle всегда гарантированно гасим любое предыдущее движение
        motor.StopMovement();
        motor.ResetSprint();

        // сбрасываем цель — idle не удерживает агрессию
        fov.ResetLockedTarget();
        motor.ResetLockTarget();

        //сбрасываем данные комбата
        combatHandler.ResetCombatState();

        if (rotateCoroutine == null) 
        rotateCoroutine = StartCoroutine(RotateToDefaultDirection());
    }

    public override AIStateResult Run()
    {

        if (fov.currentTarget != null)
        {
            bool isTargetVisible = fov.IsTargetVisible();

            if (!isTargetVisible || artillery == null || !artillery.IsTargetInLaunchRange(fov.currentTarget))
                return AIStateResult.Chase;

            if (artillery.CanLaunch())
                artillery.TryLaunch(fov.currentTarget);
            
            return AIStateResult.None;
        }

        // ищем потенциальные цели
        fov.CheckTargets();

      
        return AIStateResult.None;
    }

    public override void Exit()
    {
        idleHandler.ResetIdleState();
        if (rotateCoroutine != null)
        {
            StopCoroutine(rotateCoroutine);
            rotateCoroutine = null;
        }
    }

    IEnumerator RotateToDefaultDirection()
    {
        float elapsed = 0;

        while(elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;
            motor.RotateToDirection(context.permamentForward);
            yield return null;
        }

        rotateCoroutine = null;
    }

  
}
