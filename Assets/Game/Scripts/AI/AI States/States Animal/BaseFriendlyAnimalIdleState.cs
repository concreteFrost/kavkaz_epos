using UnityEngine;

public abstract class BaseFriendlyAnimalIdleState : AIState<AnimalFriendlyBrainContext>
{

    private AnimalAnimatorController animatorController;
    private CharacterAudioManager audioManager;

    #region Special Action

    [Header("Спец действие")]
    [SerializeField, Min(4f), Tooltip("Минимальная пауза перед следующей попыткой запустить действие, в секундах.")]
    private float minSpecialActionTime = 4f;

    [SerializeField, Min(0.1f), Tooltip("Максимальная пауза перед следующей попыткой запустить действие, в секундах.")]
    private float maxSpecialActionTime = 10f;

    [SerializeField, Range(0f, 1f), Tooltip("Вероятность запустить специальное действие после очередной паузы.")]
    private float specialActionChance = 0.7f;

    private float timeUntilSpecialAction;

    #endregion

    #region Voice
    [SerializeField, Min(4f), Tooltip("Минимальная пауза до воспроизведения голоса.")]
    private float minVoiceTime = 4f;
    [SerializeField, Min(7f), Tooltip("Макс пауза до воспроизведения голоса.")]
    private float maxVoiceTime = 7f;
    private float timeUntilVoice;
    #endregion



    /// <summary>Получает зависимости и запускает таймеры голосов и специальных действий.</summary>
    public override void Enter()
    {
        animatorController = context.animatorController;
        audioManager = context.audioController;
        ResetSpecialActionTimer();
        ResetPlayVoiceChance();

        bool willPlayVoiceAtStart = Random.value > 0.8f;

        if (audioManager != null && willPlayVoiceAtStart)
        {
            audioManager.PlayAlert();
        }
    }

    /// <summary>Периодически запускает специальное действие, оставаясь в состоянии покоя.</summary>
    public override AIStateResult Run()
    {
        UpdateVoice();

        if (specialActionChance <= 0f || animatorController.isSpecialActionInProgress)
            return AIStateResult.None;

        timeUntilSpecialAction -= Time.deltaTime;
        if (timeUntilSpecialAction > 0f)
            return AIStateResult.None;

        ResetSpecialActionTimer();
        if (Random.value <= specialActionChance)
            animatorController.PlayClipCrossFade(animatorController.GetSpecialActionName());

        return AIStateResult.None;
    }

    /// <summary>Завершает ожидание. При следующем входе время покоя выбирается заново.</summary>
    public override void Exit() { }

    /// <summary>Воспроизводит голос по истечении очередной паузы.</summary>
    private void UpdateVoice()
    {
        if (audioManager == null) return;

        timeUntilVoice -= Time.deltaTime;

        if (timeUntilVoice <= 0)
        {
            audioManager.PlayAlert();
            ResetPlayVoiceChance();
        }
    }

    /// <summary>Задаёт случайную паузу, которая отсчитывается только между действиями.</summary>
    private void ResetSpecialActionTimer()
    {
        timeUntilSpecialAction = Random.Range(minSpecialActionTime, Mathf.Max(minSpecialActionTime, maxSpecialActionTime));
    }
    /// <summary>
    /// Задаёт случайную паузу до воспроизведения голоса
    /// </summary>
    private void ResetPlayVoiceChance()
    {
        timeUntilVoice = Random.Range(minVoiceTime, Mathf.Max(minVoiceTime, maxVoiceTime));
    }
}
