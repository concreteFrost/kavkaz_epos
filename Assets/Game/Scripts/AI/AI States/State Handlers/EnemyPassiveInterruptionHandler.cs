using UnityEngine;

[System.Serializable]
public class EnemyPassiveInterruptionHandler
{
    private Transform self;
    private IEnemyPerception fov;
    private IDamagable damageController;

    public void Init(Transform self, IEnemyPerception fOVController, IDamagable damageController)
    {
        this.self = self;
        fov = fOVController;
        this.damageController = damageController;
    }

    public void OnDamageTaken(IAttackSource attackSource) => ReactOnDamage(attackSource);

    /// <summary>Назначает источник удара целью, если своей цели ещё нет.</summary>
    public void ReactOnDamage(IAttackSource source)
    {
        if (source == null || damageController.IsDead || fov.currentTarget != null) return;
        Transform origin = source.Source();
        if (origin == null || origin == self) return;
        var target = origin.GetComponentInChildren<IDamagable>();
        if (target == null || target.IsDead || target == damageController) return;
        fov.SetLockedTarget(target);
    }
}
