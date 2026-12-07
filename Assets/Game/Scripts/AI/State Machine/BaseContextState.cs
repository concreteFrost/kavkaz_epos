/// <summary>Ограничивает доступ состояния его контрактом, сохраняя типизированную инициализацию мозга.</summary>
public abstract class BaseContextState<TContext, TView> : AIState<TContext> where TContext : TView
{
    protected new TView context;

    public override void Init(TContext context)
    {
        base.Init(context);
        this.context = context;
    }
}
