using UnityEngine;
using System;

public class PlayerGameInput : MonoBehaviour
{
    public PlayerInputReader reader;
    private PlayerLocomotionActionHandler locomotion;
    private PlayerCombatActionHandler combat;
    private PlayerQuickSlotActionHandler quickSlots;
    private PlayerTargetLock targetLock;
    private PlayerAnimatorController animator;

    private PlayerUIManager uiManager;

    public static Action ProceedDialogue;
    public static Action QuitDialogue;

    PlayerCameraManager cameraManager;

    private Transform movementReference;



    public void Init(
        PlayerInputReader reader,
        PlayerLocomotionActionHandler locomotion,
        PlayerCombatActionHandler combatHandler,
        PlayerQuickSlotActionHandler quickSlotHandler,
        PlayerAnimatorController animatorController,
        PlayerTargetLock targetLock,
        PlayerUIManager uiManager
      
        )
    {
        this.reader = reader;
        this.locomotion = locomotion;
        this.combat = combatHandler;
        this.quickSlots = quickSlotHandler;
        this.animator = animatorController;
        this.targetLock = targetLock;
        this.uiManager = uiManager;
    }


    private void Update()
    {
        

        HandleMovement();

        locomotion.MoveAndRotate(GetMovementDirection(reader.Move));

        HandleCombat();
        HandleInteraction();
        HandleDialogue();
        HandeMenuPressed(); 
        HandleOpenInventory();

    }

    private void FixedUpdate()
    {
        animator.UpdateAnimatorParameters();
    }


    #region Movement Reference

    public void SetMovementReference(Transform reference)
    {
        movementReference = reference;
    }

    public void ClearMovementReference(Transform reference)
    {
        if (movementReference == reference)
            movementReference = null;
    }

    private Vector3 GetMovementDirection(Vector2 input)
    {
        Vector3 direction = new Vector3(input.x, 0f, input.y);

        if (movementReference == null)
            return direction;

        float yaw = movementReference.eulerAngles.y;
        return Quaternion.Euler(0f, yaw, 0f) * direction;
    }

    #endregion


    private void HandleMovement()
    {
        locomotion.Sprint(reader.SprintHeld);


        if (reader.JumpPressed)
        {
            locomotion.HandleJumpOrDodge(reader.Move);
            reader.Consume(ref reader.JumpPressed);
        }
    }

    private void HandleCombat()
    {
        if (reader.PowerAttackGamepadPressed)
        {
            combat.PerformPowerAttack();
            reader.Consume(ref reader.PowerAttackGamepadPressed);
            return;
        }

        if (reader.ChargeHeld && reader.AttackPressed)
        {
            combat.PerformPowerAttack();
            reader.Consume(ref reader.AttackPressed);
            return;
        }

        if (reader.AttackPressed)
        {
            combat.PerformAttack();

            reader.Consume(ref reader.AttackPressed);
        }


        if (reader.EmitPressed)
        {
            combat.PerformEmit();
            reader.Consume(ref reader.EmitPressed);
        }

        if (reader.PushPressed)
        {
            combat.PerformPush();
            reader.Consume(ref reader.PushPressed);
        }

        if (reader.BlockHeld)
        {
            combat.PerformBlock();

        }
        else
        {
            combat.CancelBlock();
        }

        if (reader.LockPressed)
        {
            targetLock.HandleSetTarget();
            reader.Consume(ref reader.LockPressed);
        }

        targetLock.SwitchTarget(reader.Look.x);

        if (reader.SpellScroll != 0)
        {
            quickSlots.ChangeSpell(reader.SpellScroll > 0 ? 1 : -1);
            reader.ConsumeScroll(ref reader.SpellScroll);
        }

     
    }

    private void HandleInteraction()
    {
        if (reader.InteractPressed)
        {
            locomotion.Interact();
            reader.Consume(ref reader.InteractPressed);
        }

        if (reader.ConsumableScroll != 0)
        {
            quickSlots.ChangeConsumable(reader.ConsumableScroll > 0 ? 1 : -1);
            reader.ConsumeScroll(ref reader.ConsumableScroll);
        }


        if (reader.ConsumePressed)
        {
            locomotion.Consume();
            reader.Consume(ref reader.ConsumePressed);
        }
    }

    private void HandleDialogue()
    {
        if (reader.ProceedDialoguePressed)
        {
           
            reader.Consume(ref reader.ProceedDialoguePressed);
            ProceedDialogue?.Invoke();
        }

        if (reader.QuitDialoguePressed)
        {
            
            reader.Consume(ref reader.QuitDialoguePressed);
            GameStateManager.Instance.SetState(GameState.Game);
            QuitDialogue?.Invoke(); 
        }
    }

    private void HandleOpenInventory()
    {
        if (!reader.InventoryPressed) return;

        uiManager.OpenInventoryPanel();
        reader.Consume(ref reader.InventoryPressed);
    }

    private void HandeMenuPressed()
    {
        if (!reader.MenuPressed) return;

        GlobalUIManager.Instance.OpenMenuPanel();
        reader.Consume(ref reader.MenuPressed);
    }

   

}
