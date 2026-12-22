using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class DialogueController : MonoBehaviour, IInteractable
{
    protected BaseHumanoidAnimatorController animatorController;
    protected CharacterStatsController statsController;
    private FriendlyNpcDialogueTurnController turnController;

    protected Queue<DialogueLine> dialogueQueue = new();

    public bool isDialogueActive = false;

    public static Action<string> DialogueStarted;
    public static Action<string> DialogueProceed;
    public static Action DialogueCompleted;

    protected bool dialogueCompleted;
    private bool isTurningToSpeaker;

    public bool wasIntroduced;


    public string InteractionName() =>
        statsController.statsSO.characterName;

    public string ActionText() => "Говорить";

    public bool HasInteracted { get; set; }

    public bool CanInteract() => true;

    public ItemInteractionType InteractType() =>
        ItemInteractionType.NPC;

    public virtual void Init(
        BaseHumanoidAnimatorController animatorController,
        CharacterStatsController statsController,
        FriendlyNpcDialogueTurnController turnController)
    {
        this.animatorController = animatorController;
        this.statsController = statsController;
        this.turnController = turnController;
    }


    private void OnEnable()
    {
        GameStateManager.GameStateChanged += OnGameStateChanged;
    }

    private void OnDisable()
    {
        GameStateManager.GameStateChanged -= OnGameStateChanged;
        // На случай уничтожения/отключения объекта
        UnsubscribeDialogueInput();
    }

    private void SubscribeDialogueInput()
    {
        PlayerGameInput.ProceedDialogue += ShowNextLine;
        PlayerGameInput.QuitDialogue += ClearDialogue;
    }

    private void UnsubscribeDialogueInput()
    {
        PlayerGameInput.ProceedDialogue -= ShowNextLine;
        PlayerGameInput.QuitDialogue -= ClearDialogue;
    }


    public void Interact(IInteractor picker)
    {
        // Первый вход в диалог
        if (!isDialogueActive)
        {
            isDialogueActive = true;
            dialogueCompleted = false;

            GameStateManager.GameStateChanged?.Invoke(
                GameState.Dialogue);

            isTurningToSpeaker = true;
            turnController.TurnTo(picker.InteractorPosition(), BeginConversation);
            return;
        }

        if (isTurningToSpeaker) return;

        ShowNextLine();
    }

    /// <summary>Открывает разговор, когда персонаж уже повернулся к собеседнику.</summary>
    private void BeginConversation()
    {
        isTurningToSpeaker = false;
        SubscribeDialogueInput();

        DialogueStarted?.Invoke(statsController.statsSO.characterName);
        StartDialogue();

        // Показываем первую реплику
        ShowNextLine();
    }

    public abstract void StartDialogue();


    protected abstract void ShowNextLine();


    protected void FillQueue(IEnumerable<DialogueLine> lines)
    {
        dialogueQueue.Clear();

        foreach (var line in lines)
        {
            dialogueQueue.Enqueue(line);
        }
    }


    protected virtual void EndDialogue()
    {

        ClearDialogue();

        GameStateManager.GameStateChanged?.Invoke(
            GameState.Game);

    }

    protected void ClearDialogue()
    {
        UnsubscribeDialogueInput();

        bool wasActive = isDialogueActive;
        isDialogueActive = false;
        isTurningToSpeaker = false;
        dialogueCompleted = true;

        DialogueCompleted?.Invoke();

        // Метод вызывается у всех персонажей при любой смене состояния игры: чужой разворот не прерываем.
        if (!wasActive) return;

        animatorController.ResetAnimator();
        turnController.ReturnToInitialRotation();
    }


    private void OnGameStateChanged(GameState state)
    {
        if (state == GameState.Dialogue)
            return;
        
        ClearDialogue();
    }




    public void LoadData(bool wasIntroduced)
    {
        this.wasIntroduced = wasIntroduced;
    }
}