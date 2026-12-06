using UnityEngine;

public class AnimalEnemyServiceLocator : AnimalServiceLocator<AnimalEnemyBrainContext>
{
    [Header("Система зрения")]
    [SerializeField, Tooltip("Точка глаз, закреплённая на голове животного.")] private Transform eyesSocket;
    [SerializeField] private UniqueId uniqueId;

    [Header("Поведение")]
    [SerializeField] protected EnemyStateTracker stateTracker;

    [Header("Система событий")]
    [SerializeField] private EnemyNotifierManager notifierManager;

    [Header("Боевая система")]
    [SerializeField] private AnimalCombatController combatController;
    [SerializeField] private AttackSource attackSource;
    [SerializeField] private AnimalStrafeMovement strafeMovement;


    private void Start() => Init();



    protected override AnimalEnemyBrainContext Context()
    {
        return new AnimalEnemyBrainContext(motor, transform.position, animatorController, audioController,
            fovController, agentController, notifierManager, stateTracker, damageController, combatController)
        {
            combatMovement = motor.GetComponent<IStrafeMovement>(),
            dodgeMovement = motor.GetComponent<IDodgeMovement>(),
            jumpState = motor.GetComponent<IJumpState>()
        };
    }

    protected override bool CanInit()
    {
        if (fovController == null || eyesSocket == null)
        {
            Debug.LogError("Назначьте FOV и точку глаз животного.", this);
            return false;
        }

        if (stateTracker == null || stateTracker.stats == null)
        {
            Debug.LogError("Назначьте трекер состояний и данные поведения животного.", this);
            return false;
        }

        if (statsManager == null || damageController == null)
        {
            Debug.LogError("Для трекера состояний и оповещений назначьте статы и получение урона животного.", this);
            return false;
        }

        if (combatController == null || attackSource == null || !combatController.IsConfigured)
        {
            Debug.LogError("Назначьте боевой контроллер животного, набор атак, область попадания и источник урона.", this);
            return false;
        }
        return true;
    }

    protected override void InitBehaviour()
    {
        string uid = uniqueId != null ? uniqueId.uniqueId : GetInstanceID().ToString();
        fovController.Init(eyesSocket, uid, motor.transform);
        attackSource.Init(transform, (int)damageController.CharacterType);
        combatController.Init(motor, animatorController, statsManager, damageController, attackSource, audioController);
        if (strafeMovement != null)
            strafeMovement.Init(motor, motor, agentController, damageController);
        if (stateTracker != null)
            stateTracker.Init(damageController, statsManager);
        if (notifierManager != null)
            notifierManager.Init(transform, fovController, damageController);
    }
}
