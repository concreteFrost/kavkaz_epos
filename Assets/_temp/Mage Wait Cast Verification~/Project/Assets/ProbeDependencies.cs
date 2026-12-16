using UnityEngine;

public enum AIStateResult { None, Idle, Chase, MoveToStartPosition }
public abstract class BaseContextState<TContext, TView> : MonoBehaviour where TContext : TView
{
    protected TView context;
    public virtual void Init(TContext value) => context = value;
    public abstract void Enter();
    public abstract AIStateResult Run();
    public abstract void Exit();
}
public interface IRangedWaitContext
{
    Transform self { get; }
    IAIMovement Motor { get; }
    IStrafeMovement CombatMovement { get; }
    IEnemyPerception fov { get; }
    FakeNavigation agentController { get; }
    IEmitter emitter { get; }
    ISpellInventory spellInventory { get; }
    EnemyWaitForTargetHandler WaitHandler { get; }
}
public class EnemyBrainContext : IRangedWaitContext
{
    public Transform self { get; set; }
    public IAIMovement Motor { get; set; } = new FakeMotor();
    public IStrafeMovement CombatMovement => null;
    public IEnemyPerception fov { get; set; } = new FakePerception();
    public FakeNavigation agentController { get; } = new FakeNavigation();
    public IEmitter emitter { get; set; } = new FakeEmitter();
    public ISpellInventory spellInventory { get; } = new FakeInventory();
    public EnemyWaitForTargetHandler WaitHandler { get; } = new EnemyWaitForTargetHandler();
    public FakeTracker stateTracker = new FakeTracker();
}
public interface IAIMovement { void StopMovement(); void ResetSprint(); void SetLockTarget(Transform target); void ResetLockTarget(); }
public class FakeMotor : IAIMovement
{
    public void StopMovement() { }
    public void ResetSprint() { }
    public void SetLockTarget(Transform target) { }
    public void ResetLockTarget() { }
}
public interface IStrafeMovement { Coroutine strafeCoroutine { get; } void SetStrafe(bool value); void StartStrafe(Transform self, Transform target); void StopStrafe(); }
public interface IEnemyPerception { FakeTarget currentTarget { get; } bool IsTargetVisible(); }
public class FakePerception : IEnemyPerception
{
    public FakeTarget currentTarget { get; set; }
    public bool IsTargetVisible() => true;
}
public class FakeTarget
{
    public Transform origin;
    public Transform GetOrigin() => origin;
    public Transform GetAimTransform() => origin;
}
public class FakeNavigation { public int AgentTypeId => 0; }
public static class NavAgentUtils { public static bool Reachable; public static bool HasCompletePath(Vector3 from, Vector3 to, int type) => Reachable; }
public interface IEmitter { bool IsEmitting { get; } void StartEmit(); void EndEmit(); }
public class FakeEmitter : IEmitter
{
    public bool Reject;
    public int Starts;
    public bool IsEmitting { get; set; }
    public void StartEmit() { Starts++; IsEmitting = !Reject; }
    public void EndEmit() => IsEmitting = false;
}
public class FakeItem { public int quantity = 5; }
public interface ISpellInventory { FakeItem CurrentItem { get; } void SelectSpell(object spell); void TopUpCurrentItem(int count); }
public class FakeInventory : ISpellInventory
{
    public FakeItem CurrentItem { get; } = new FakeItem();
    public void SelectSpell(object spell) { }
    public void TopUpCurrentItem(int count) => CurrentItem.quantity += count;
}
public class EnemyWaitForTargetHandler
{
    public int CompletedCasts;
    public void ResetWaitState() { }
    public bool CanAttack() => true;
    public bool ShouldReposition() => false;
    public void UpdateWaitTimer() { }
    public bool HasWaitTimerExceeded() => false;
    public void ResetDistanceAttackTimer() => CompletedCasts++;
}
public class FakeTracker { public EnemyPhaseController phaseController = new EnemyPhaseController(); }
public class EnemyPhaseController { public object CurrentPhase => this; }
public class FakeSpell { public object spell = new object(); }
public static class EnemyPhaseSpellSelector { public static FakeSpell Select(object phase, float distance, bool allowMelee) => new FakeSpell(); }
