using System.Collections;
using UnityEngine;

public class EnemyStrafeState : BaseContextState<EnemyBrainContext, IStrafeStateContext>
{
    // ссылки на контекст
    private EnemyStrafeHandler strafeHandler;


    private IEnemyPerception fov;
    private IAIMovement motor;
    private IStrafeMovement strafeMovement;



    public override void Enter()
    {

        fov = context.fov;
        strafeHandler = context.StrafeHandler;




        motor = context.Motor;
        strafeMovement = context.CombatMovement;

        // без цели стрейф не имеет смысла
        if (fov.currentTarget == null)
            return;

        // сбрасываем и инициализируем таймеры состо€ни€ стрейфа

        motor.IsSprinting = false;
        strafeHandler.ResetStrafeState();
        strafeHandler.SetNewMaxInStrafeTime();

        // полностью останавливаем обычное перемещение
        motor.StopMovement();

        // включаем режим стрейфа (вли€ет на скорость / анимации)
        strafeMovement.SetStrafe(true);

        // фиксируем поворот тела на цель
        motor.SetLockTarget(fov.currentTarget.GetAimTransform());

        motor.IsSprinting = false;

        // сообщаем FOV, что цель сейчас залочена
        //fov.ToggleLockState(true);
    }

    public override AIStateResult Run()
    {

        if (fov.currentTarget == null)
            return AIStateResult.Idle;

        context.Defense?.SetDefense(true);

        Transform target = context.fov.currentTarget.GetOrigin();

        // обновл€ем врем€, проведЄнное в стрейфе
        strafeHandler.UpdateTimeInStrafeState();

        // стрейф длилс€ достаточно Ч переходим в погоню
        if (strafeHandler.IsStrafeTimeFinished())
            return AIStateResult.Chase;

        Transform self = context.self;

        // провер€ем дистанцию до цели
        float distance = Vector3.Distance(
            self.position,
            fov.currentTarget.GetOrigin().position
        );

        // цель ушла слишком далеко Ч стрейф больше не имеет смысла
        if (strafeHandler.IsStrafeTargetFar(distance))
            return AIStateResult.Chase;

        // запускаем корутину стрейфа один раз
        if (strafeMovement.strafeCoroutine == null)
            strafeMovement.StartStrafe(self, target);

        return AIStateResult.None;
    }

    public override void Exit()
    {

        strafeMovement.StopStrafe();
        motor.ResetLockTarget();
        strafeMovement.SetStrafe(false);
        //fov.ToggleLockState(false);

        context.Defense?.SetDefense(false);
    }

   

  
}
