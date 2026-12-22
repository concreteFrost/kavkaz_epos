using UnityEngine;

public class FriendlyNpcServiceLocator : BaseHumanoidAiServiceLocator
{
    [Header("Система взаимодействия")]
    [SerializeField] private HumanoidAiInteractionController interaction;

    [Header("Боевая система")]
    [SerializeField] private BaseHumanoidCombatController combatController;
    [SerializeField] private HumanoidWeaponSetter weaponSetter;
    [SerializeField] private AttackSource attackSource;
    [SerializeField] private CharacterWeaponInventory weaponInventory;

    [Header("Система зрения")]
    public EnemyFOVController fovController;
    [SerializeField, Tooltip("Поворачивает голову персонажа к проходящему мимо игроку.")]
    private FriendlyNpcLookController lookController;

    [Header("Диалоговая Система")]
    public DialogueController dialogueController;
    [SerializeField, Tooltip("Разворачивает персонажа к игроку перед диалогом и возвращает обратно после него.")]
    private FriendlyNpcDialogueTurnController dialogueTurnController;

    public override void Init()
    {
     
        base.Init();

        InteractionInit();
        DialoguesInit();
        CombatInit();
        LookInit();
    }

    protected override void AnimatorInit()
    {
        animatorController = new EnemyAIAnimatorController();
        animatorController.Init(animator: animator, overrideController: overrideController, audioManager: characterAudioManager, motor: motor, combatController: combatController, targetLock: fovController, damageController: damageController, pushReceiver: pushReceiver);
    }

    protected override void LifecycleInit() { }



    private void LookInit()
    {
        lookController.Init(motor: motor, ik: ik, eyes: boneSocket.GetEyesSocket);
    }

    private void DialoguesInit()
    {
        dialogueTurnController.Init(self: transform, animatorController: animatorController, damageController: damageController, lookController: lookController);
        dialogueController.Init(animatorController: animatorController, statsController: statsManager, turnController: dialogueTurnController);
    }
    private void InteractionInit()
    {
        interaction.Init(collectorId: uniqueId.uniqueId, self: transform, statsController: statsManager, statsModifier: statsModifier, animatorController: animatorController, combatInventory: weaponSetter, damageController: damageController, attackSource: attackSource, lifeCycle: lifecycle);
    }


    private void CombatInit()
    {
        //всегда инициализировать ранььше combatInventory потому что переставив их местами у оружия attack source может быть null
        attackSource.Init(sourcePosition: transform, sourceId: (int)damageController.CharacterType);
        combatController.Init(combatInventory: weaponSetter, animatorController: animatorController, damageController: damageController);
        weaponSetter.Init(boneSocket: boneSocket, animatorController: animatorController, combatController: combatController, collector: interaction, enableWeaponBreakdown: false);
        weaponInventory.Init(weaponSetter);
    }
}
