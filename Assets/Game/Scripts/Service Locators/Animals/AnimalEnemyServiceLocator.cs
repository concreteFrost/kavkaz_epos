using UnityEngine;

[RequireComponent(typeof(UniqueId))]
public class AnimalEnemyServiceLocator : AnimalServiceLocator<AnimalEnemyBrainContext>
{
    [Header("Система зрения")]
    [SerializeField, HideInInspector] private Transform eyesSocket;
    [SerializeField] private UniqueId uniqueId;
    public string uid;

    private Transform EyesSocket => boneSocket != null ? boneSocket.GetEyesSocket : eyesSocket;

    [Header("Поведение")]
    [SerializeField] protected EnemyStateTracker stateTracker;

    [Header("Система событий")]
    [SerializeField] private EnemyNotifierManager notifierManager;
    [SerializeField] private InterruptionManager interruptionManager;

    [Header("Боевая система")]
    [SerializeField] private AnimalCombatController combatController;
    [SerializeField] private AttackSource attackSource;
    [SerializeField] private AnimalStrafeMovement strafeMovement;


    private void Start()
    {
        if (FindAnyObjectByType<CharactersManager>() == null)
        {
            Debug.Log("no character manager found. Initializing character in test mode");
            Init();
        }
    }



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
        if (uniqueId == null) uniqueId = GetComponent<UniqueId>();
        if (uniqueId == null || string.IsNullOrEmpty(uniqueId.uniqueId))
        {
            Debug.LogError("Назначьте постоянный идентификатор животного для сохранения и загрузки.", this);
            return false;
        }

        if (fovController == null || EyesSocket == null)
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
        uid = uniqueId.uniqueId;
        fovController.Init(EyesSocket, uid, motor.transform);
        if (interruptionManager != null)
            interruptionManager.Init(transform, damageController, null, fovController);
        attackSource.Init(transform, (int)damageController.CharacterType);
        combatController.Init(motor, animatorController, statsManager, damageController, attackSource, audioController);
        if (strafeMovement != null)
            strafeMovement.Init(motor, motor, agentController, damageController);
        if (stateTracker != null)
            stateTracker.Init(damageController, statsManager, lifecycle);
        if (notifierManager != null)
            notifierManager.Init(transform, fovController, damageController);
    }
}
