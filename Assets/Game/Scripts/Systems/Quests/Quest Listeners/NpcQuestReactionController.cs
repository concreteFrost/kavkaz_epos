using System;
using UnityEngine;

/// <summary>Реакция дружественного персонажа на выполнение указанного квеста: меняет позу покоя.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("AI/NPC Quest Reaction Controller")]
public sealed class NpcQuestReactionController : QuestCompletionObserver
{
    [Serializable]
    private struct IdlePose
    {
        [Tooltip("Зацикленный клип покоя. Если пусто, используется обычный Idle персонажа.")]
        public AnimationClip clip;
        [Tooltip("Персонаж стоит на ногах. Если выключено (сидит, лежит), он не поворачивается корпусом к игроку, а вместо поклона проигрывается обычный жест.")]
        public bool isStanding;
    }

    [SerializeField, Tooltip("Квест, на выполнение которого реагирует персонаж. Если пусто, персонаж ведёт себя как обычно.")]
    private QuestSO targetQuest;
    [SerializeField, Tooltip("Поза до выполнения квеста.")]
    private IdlePose beforeQuest;
    [SerializeField, Tooltip("Поза после выполнения квеста.")]
    private IdlePose afterQuest = new IdlePose { isStanding = true };

    private BaseHumanoidAnimatorController animatorController;

    /// <summary>Включает позу, соответствующую текущему состоянию квеста.</summary>
    public void Init(BaseHumanoidAnimatorController animatorController)
    {
        if (targetQuest == null) return;

        this.animatorController = animatorController;

        bool isCompleted = GlobalQuestManager.Instance != null && GlobalQuestManager.Instance.IsQuestCompleted(targetQuest);
        Apply(isCompleted ? afterQuest : beforeQuest);
    }

    protected override void React(QuestSO questSO)
    {
        if (animatorController == null || questSO.id != targetQuest.id) return;

        Apply(afterQuest);
    }

    private void Apply(IdlePose pose) => animatorController.OverrideIdle(pose.clip, pose.isStanding);

    private void OnValidate()
    {
        WarnIfNotLooping(beforeQuest.clip);
        WarnIfNotLooping(afterQuest.clip);
    }

    private void WarnIfNotLooping(AnimationClip clip)
    {
        if (clip != null && !clip.isLooping)
            Debug.LogWarning($"Клип {clip.name} не зациклен: персонаж застынет в конце. Включите Loop Time в настройках импорта.", this);
    }
}
