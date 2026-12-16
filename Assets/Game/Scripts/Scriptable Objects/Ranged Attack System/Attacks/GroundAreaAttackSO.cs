using System.Collections;
using UnityEngine;

/// <summary>Размещает удары возле живой цели или источника без цели; каждая точка фиксируется при создании.</summary>
[CreateAssetMenu(fileName = "attack_ground_area", menuName = ScriptablePaths.PROJECTILE_ATTACK_PATH + "/Ground Area Attack")]
public sealed class GroundAreaAttackSO : ProjectileAttackSO
{
    [SerializeField, Tooltip("Смещение появления магии по оси Y")]
    private float yOffset = 0.1f;
    [SerializeField, Min(0f), Tooltip("Радиус разброса точек вокруг цели. Ноль направляет каждый удар в её текущую позицию.")]
    private float scatterRadius = 5f;
    [SerializeField, Min(0f), Tooltip("Высота начала проверки поверхности над выбранной точкой.")]
    private float probeHeight = 6f;
    [SerializeField, Min(0f), Tooltip("Глубина поиска поверхности под выбранной точкой.")]
    private float probeDepth = 16f;
    [SerializeField, Range(0f, 1f), Tooltip("Минимальная вертикальная составляющая нормали поверхности. Исключает слишком крутые склоны.")]


    private float minGroundNormalY = 0.5f;
    [SerializeField, Tooltip("Слои поверхности. Исключите персонажей и объекты эффектов.")]
    private LayerMask groundMask = 1;

    public override void Execute(IEmitter emitter, int amount, float spawnDelay)
    {
        if (amount <= 0) return;
        emitter.EmitWithDelay(SpawnRoutine(emitter, amount, spawnDelay));
    }

    private IEnumerator SpawnRoutine(IEmitter emitter, int amount, float spawnDelay)
    {
        var projectile = emitter.Projectile();
        var source = emitter.AttackSource();
        var sourceTransform = source.Source();
        var sourceDamage = sourceTransform.GetComponentInChildren<IDamagable>();
        var target = emitter.Target();
        float multiplier = emitter.DamageMultiplier();
        var delay = spawnDelay > 0f ? new WaitForSeconds(spawnDelay) : null;

        for (int i = 0; i < amount; i++)
        {
            if (sourceTransform == null || !sourceTransform.gameObject.activeInHierarchy
                || (sourceDamage != null && sourceDamage.IsDead))
                yield break;

            bool hasTarget = target != null && !(target is Object targetObject && targetObject == null)
                && !target.IsDead;
            var targetTransform = hasTarget ? target.GetOrigin() : null;
            Vector3 point = targetTransform != null ? targetTransform.position : sourceTransform.position;
            if (TryFindGround(point, out var groundPoint))
            {

                Vector3 groundPointWithOffset = new Vector3(groundPoint.x, groundPoint.y + yOffset, groundPoint.z);
                projectile.CreateProjectile(groundPointWithOffset, hasTarget ? target : null, source, Vector3.down, multiplier);
            }

            if (i < amount - 1) yield return delay;
        }
    }

    private bool TryFindGround(Vector3 center, out Vector3 point)
    {
        Vector2 offset = Random.insideUnitCircle * scatterRadius;
        Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);
        if (Physics.Raycast(candidate + Vector3.up * probeHeight, Vector3.down, out var hit,
                probeHeight + probeDepth, groundMask, QueryTriggerInteraction.Ignore)
            && hit.normal.y >= minGroundNormalY)
        {
            point = hit.point;
            return true;
        }

        point = default;
        return false;
    }
}
