/// <summary>Общий жизненный цикл специального действия ИИ.</summary>
public class BaseAISpecialMove : BaseContextState<EnemyStateContext, ISpellActionContext>
{
    public bool isFinished;

    public override void Enter() => isFinished = false;

    public override void Exit()
    {
        StopAllCoroutines();
        isFinished = true;
    }

    public override AIStateResult Run() => isFinished ? AIStateResult.Chase : AIStateResult.None;

    public virtual void OnFightEnded() { }
}
