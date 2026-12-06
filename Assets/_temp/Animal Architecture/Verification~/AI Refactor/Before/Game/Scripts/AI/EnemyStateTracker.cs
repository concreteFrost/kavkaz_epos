using UnityEngine;

public class EnemyStateTracker : MonoBehaviour
{
    public CharacterBehaviourStatsSO stats;
    
    private IDamagable damageController;

    public EnemyIdleHandler idleHandler;
    public EnemyPatrolHandler patrolHandler;
    public EnemyChaseHandler chaseHandler;  
 
    public EnemyCombatHandler combatHandler; 
    public EnemyWaitForTargetHandler waitForTargetHandler;
    public EnemyStrafeHandler strafeHandler;


    public void Init(
        IDamagable damageController,
        CharacterStatsController statsController
        )
    {
        UnsubscribeDamage();
        idleHandler = new EnemyIdleHandler(stats);
        patrolHandler = new EnemyPatrolHandler(stats);
        chaseHandler = new EnemyChaseHandler(stats);

        this.damageController = damageController;

        combatHandler = new EnemyCombatHandler(stats, statsController);

        waitForTargetHandler = new EnemyWaitForTargetHandler(stats);

        strafeHandler = new EnemyStrafeHandler(stats);
        if (isActiveAndEnabled)
            SubscribeDamage();

     
     
    }


    private void OnEnable() => SubscribeDamage();
    private void OnDisable() => UnsubscribeDamage();

    private void SubscribeDamage()
    {
        if (damageController == null) return;

        damageController.DamageTaken += combatHandler.OnDamageTaken;
        damageController.DamageTaken += waitForTargetHandler.OnDamageTaken;
        damageController.DamageTaken += strafeHandler.OnDamageTaken;
    }

    private void UnsubscribeDamage()
    {
        if (damageController == null) return;

        damageController.DamageTaken -= combatHandler.OnDamageTaken;
        damageController.DamageTaken -= waitForTargetHandler.OnDamageTaken;
        damageController.DamageTaken -= strafeHandler.OnDamageTaken;
    }
}
