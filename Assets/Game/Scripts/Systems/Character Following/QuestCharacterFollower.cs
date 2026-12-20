using UnityEngine;

/// <summary>Запускает квест при начале сопровождения, если игрок ещё не получил его в диалоге.</summary>
public sealed class QuestCharacterFollower : BaseCharacterFollower
{
    [Tooltip("Квест, который завершится при входе сопровождаемого в соответствующий пункт прибытия.")]
    public QuestSO quest;

    public override bool CanInteract()
    {
        var quests = GlobalQuestManager.Instance;
        return base.CanInteract() && quest != null && quests != null && !quests.IsQuestCompleted(quest);
    }

    public override void Interact(IInteractor picker)
    {
        if (!CanInteract())
        {
            Debug.Log("cant interract");
            return;
        }
        base.Interact(picker);
        if (!IsFollowing) return;

        var quests = GlobalQuestManager.Instance;
        foreach (var instance in quests.allQuests)
            if (instance.state.questId == quest.id) return;

        quests.StartNewQuest(quest);
        QuestNpcDialogueController.QuestStarted?.Invoke(quest.questName);
    }
}
