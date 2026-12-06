using UnityEngine;
public class AnimalEnemyIdleState : EnemyIdleState
{

    ISpecialActionAnimator animatorController;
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


    public override void Enter()
    {
        base.Enter();

        ResetSpecialActionTimer();

        animatorController = context.SpecialActionAnimator;
    }

    public override AIStateResult Run()
    {
        var result = base.Run();
        if (result != AIStateResult.None) return result;
        if (specialActionChance <= 0f || animatorController == null || animatorController.IsSpecialActionInProgress)
            return AIStateResult.None;

        timeUntilSpecialAction -= Time.deltaTime;
        if (timeUntilSpecialAction > 0f) return AIStateResult.None;

        ResetSpecialActionTimer();
        if (Random.value <= specialActionChance && animatorController.TryPlaySpecialAction())
            audioManager?.PlaySpecialAction();

        return AIStateResult.None;
    }

    public override void Exit()
    {
        base.Exit();
    }


    /// <summary>Задаёт случайную паузу, которая отсчитывается только между действиями.</summary>
    private void ResetSpecialActionTimer()
    {
        timeUntilSpecialAction = Random.Range(minSpecialActionTime, Mathf.Max(minSpecialActionTime, maxSpecialActionTime));
    }

}
