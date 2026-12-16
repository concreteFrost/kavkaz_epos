using UnityEngine;

public class EnemyServiceLocator : BaseHumanoidAiServiceLocator
{

    [Header("Система взаимодействия")]
    [SerializeField] private HumanoidAiInteractionController interaction;

    [Header("Боевая система")]
    [SerializeField] private BaseHumanoidCombatController combatController;
    [SerializeField] private HumanoidWeaponSetter weaponSetter;
    [SerializeField] private AttackSource attackSource;
    [SerializeField] private CharacterWeaponInventory weaponInventory;

    [Header("Магичкеская система")]
    [SerializeField] private CharacterEmitter emitter;
    [SerializeField] private CharacterSpellInventory spellInventory;

    [Header("Система прерывания состояний")]
    [SerializeField] private InterruptionManager interruptionManager;

    [Header("Система зрения")]
    public EnemyFOVController fovController;

    [Header("Мозг")]
    public EnemyBrain brain;
    [SerializeField] protected EnemyStateTracker stateTracker;

    [Header("Система событий")]
    [SerializeField] private EnemyNotifierManager notifierManager;

    

    protected override void AnimatorInit()
    {
        animatorController = new EnemyAIAnimatorController();
        animatorController.Init(animator: animator, overrideController: overrideController, audioManager:characterAudioManager, motor: motor, combatController: combatController, targetLock: fovController, damageController: damageController, pushReceiver: pushReceiver);
    }
    public override void Init()
    {
        base.Init();

     
        InteractionInit();
        FovInit();
        CombatInit();
        SpellInit();
        //notifierManager.Init()
        BrainInit();
        InterruptorsInit();


    }

    /// <summary>Принимает профиль и сценовые привязки до инициализации созданного врага.</summary>
    public void ConfigurePhases(EnemyPhaseConfiguration configuration) => stateTracker.phaseController.Configure(configuration);

    private void FovInit()
    {
        fovController.Init(boneSockets: boneSocket, fovId: uid, viewDirection: motor.transform);
    }

    private void InteractionInit()
    {
        interaction.Init(collectorId:uniqueId.uniqueId, self: transform,statsController:statsManager,statsModifier:statsModifier ,animatorController: animatorController, combatInventory: weaponSetter, damageController: damageController, attackSource: attackSource,lifeCycle:lifecycle);
    }

    private void CombatInit()
    {
        //всегда инициализировать ранььше combatInventory потому что переставив их местами у оружия attack source может быть null
        attackSource.Init(sourcePosition: transform, sourceId: (int)damageController.CharacterType);
        combatController.Init(combatInventory: weaponSetter, animatorController: animatorController, damageController: damageController);
        weaponSetter.Init(boneSocket:boneSocket,animatorController: animatorController, combatController: combatController, collector: interaction, enableWeaponBreakdown:false);
        weaponInventory.Init(weaponSetter);
    }

    private void SpellInit()
    {
        spellInventory.Init();
        spellInventory.SetDefaultQuickSlotData();
        emitter.Init(source: attackSource, animatorController: animatorController, targetLocker: fovController, boneSockets: boneSocket,spellInventory:spellInventory,statsController:statsManager);
       
    }

    private void InterruptorsInit()
    {
        notifierManager.Init(self: transform, fov: fovController, damageController:damageController);
        interruptionManager.Init(damageController: damageController, pushReceiver: pushReceiver, fOVController:fovController, self:transform);
    }

    protected override void LifecycleInit()
    {
        lifecycle.Init(damagable: damageController, statsController: statsManager,statsModifier:statsModifier,audioManager:characterAudioManager, ragdollController: ragdollController, brain: brain, startingPosition:transform.position,pointsEmitter:pointsEmitter, self:transform, distributer:lootDistributer, fovController:fovController, combatController:combatController, emitter:emitter, motor:motor);
    }


    protected  void BrainInit()
    {

        stateTracker.Init(damageController: damageController, statsController: statsManager, lifecycle: lifecycle);

        EnemyBrainContext brainContext = brain.CreateContext();
        brainContext.permamentPosition = transform.position;
        brainContext.permamentForward = transform.forward;
        brainContext.self = transform;
        brainContext.animator = animator;
        brainContext.AnimatorController = animatorController;
        brainContext.motor = motor;
        brainContext.controller = controller;
        brainContext.stats = statsManager;
        brainContext.damageController = damageController;
        brainContext.combat = combatController;
        brainContext.defense = combatController;
        brainContext.weaponSetter = weaponSetter;
        brainContext.emitter = emitter;
        brainContext.spellInventory = spellInventory;
        brainContext.fov = fovController;
        brainContext.interact = interaction;
        brainContext.stateTracker = stateTracker;
        brainContext.agentController = agentController;
        brainContext.ragdollController = ragdollController;
        brainContext.notifierManager = notifierManager;
        brainContext.audioManager = characterAudioManager;

        brain.Init(brainContext);
    }

    private void OnDisable()
    {
        
    }




}
