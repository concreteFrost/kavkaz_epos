using UnityEngine;

public abstract class BasePatrolState<TContext> : BaseContextState<TContext, IPatrolStateContext> where TContext : IPatrolStateContext
{

    [SerializeField, Min(1), Tooltip("РљРѕР»РёС‡РµСЃС‚РІРѕ РїРѕРїС‹С‚РѕРє РЅР°Р№С‚Рё РґРѕСЃС‚РёР¶РёРјСѓСЋ С‚РѕС‡РєСѓ РїСЂРѕРіСѓР»РєРё.")]
    private int maxDestinationAttempts = 10;
    [SerializeField, Min(0f), Tooltip("РњР°РєСЃРёРјР°Р»СЊРЅРѕРµ СЂР°СЃСЃС‚РѕСЏРЅРёРµ РїРѕРёСЃРєР° С‚РѕС‡РєРё РЅР° NavMesh, РІ РјРµС‚СЂР°С….")]
    private float sampleDistance = 2f;
    [SerializeField, Min(0f), Tooltip("РћРіСЂР°РЅРёС‡РµРЅРёРµ РІСЂРµРјРµРЅРё РїСЂРѕРіСѓР»РєРё. РќРѕР»СЊ РѕС‚РєР»СЋС‡Р°РµС‚ РѕРіСЂР°РЅРёС‡РµРЅРёРµ.")]
    private float maxWalkTime;
    [SerializeField, Tooltip("Р’С‹Р±РёСЂР°С‚СЊ С‚РѕС‡РєРё РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ РёСЃС…РѕРґРЅРѕР№ РїРѕР·РёС†РёРё, Р° РЅРµ С‚РµРєСѓС‰РµР№.")]
    private bool patrolFromHome;

    private IAIMovement motor;
    private IAINavigation agentController;
    private IEnemyPerception fov;
    private EnemyPatrolHandler patrolStateTracker;
    private IEnemyNotifier notifierManager;
    private bool hasDestination;
    private float walkUntil;

    public override void Enter()
    {
        motor = context.Motor;
        fov = context.fov;
        agentController = context.agentController;
        patrolStateTracker = context.PatrolHandler;
        notifierManager = context.notifierManager;

        fov.ResetLockedTarget();
        motor.ResetLockTarget();
        motor.ResetSprint();

        hasDestination = TryStartWalk();
        walkUntil = Time.time + maxWalkTime;
    }

    private bool TryStartWalk()
    {
        if (!agentController.IsOnNavMesh) return false;

        if (patrolStateTracker.HasReachedMaxWalks())
        {
            patrolStateTracker.ResetPatrol();
            return motor.TryMoveTo(context.permamentPosition);
        }

        Vector3 origin = patrolFromHome ? context.permamentPosition : context.self.position;
        float radius = patrolStateTracker.GetMaxPatrolRadius();
        for (int i = 0; i < maxDestinationAttempts; i++)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 candidate = origin + new Vector3(offset.x, 0f, offset.y);
            if (!agentController.TryProjectToNavMesh(candidate, sampleDistance, out Vector3 destination)) continue;

            Vector3 fromOrigin = destination - origin;
            fromOrigin.y = 0f;
            if (patrolFromHome && fromOrigin.sqrMagnitude > radius * radius) continue;
            if (!motor.TryMoveTo(destination)) continue;

            patrolStateTracker.IncrementWalks();
            return true;
        }

        return false;
    }

    public override AIStateResult Run()
    {
        if (fov.currentTarget != null)
        {
            if (notifierManager != null)
                notifierManager.Notify(fov.currentTarget);
            return AIStateResult.Chase;
        }

        fov.CheckTargets();

        if (!hasDestination || !agentController.HasActivePath || agentController.HasReachedDestination())
            return AIStateResult.Idle;
        if (maxWalkTime > 0f && Time.time >= walkUntil)
            return AIStateResult.Idle;

        return AIStateResult.None;
    }

    public override void Exit() => motor.StopMovement();
}
