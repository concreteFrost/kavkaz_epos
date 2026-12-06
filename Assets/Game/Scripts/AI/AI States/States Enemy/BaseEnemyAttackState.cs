public abstract class BaseEnemyAttackState : BaseEnemyCombatState<EnemyBrainContext, IEnemyCombatContext>
{
    protected override void CancelRangedAttack() => context.emitter?.EndEmit();
}
