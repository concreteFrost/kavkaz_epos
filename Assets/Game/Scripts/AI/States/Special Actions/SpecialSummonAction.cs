using System.Collections.Generic;
using UnityEngine;

/// <summary>Призывает помощников босса и очищает их после завершения битвы.</summary>
public class SpecialSummonAction : BaseAISpecialMove
{
    public GameObject summonPrefab;
    public Transform summonPosition;
    [SerializeField] private int summonAmount = 1;
    [SerializeField] private float summonSpread = 1f;

    private readonly List<EnemyServiceLocator> spawnedEnemies = new List<EnemyServiceLocator>();
    private IEnemyPerception fov;
    public bool wasSummoned;

    public override void Init(EnemyStateContext context)
    {
        base.Init(context);
        fov = context.fov;
    }

    public override void Enter()
    {
        base.Enter();
        wasSummoned = false;
    }

    public override AIStateResult Run()
    {
        if (summonPosition == null)
        {
            Debug.LogError("Назначьте точку призыва для SpecialSummonAction.", this);
            return AIStateResult.Chase;
        }

        if (!wasSummoned)
        {
            Summon();
            wasSummoned = true;
        }

        return AIStateResult.Chase;
    }

    public override void Exit()
    {
        base.Exit();
        wasSummoned = true;
    }

    private void Summon()
    {
        var target = fov.currentTarget;
        for (int i = 0; i < summonAmount; i++)
        {
            GameObject go = Instantiate(summonPrefab, GetRandomSummonPosition(), Quaternion.identity);
            EnemyServiceLocator locator = go.GetComponent<EnemyServiceLocator>();
            locator.Init();
            spawnedEnemies.Add(locator);

            if (target != null)
                locator.fovController.SetLockedTarget(target);
        }
    }

    private Vector3 GetRandomSummonPosition()
    {
        Vector3 randomOffset = Random.insideUnitSphere * summonSpread;
        randomOffset.y = 0;
        return summonPosition.position + randomOffset;
    }

    public override void OnFightEnded()
    {
        foreach (var locator in spawnedEnemies)
        {
            if (locator != null)
                locator.lifecycle.PerformDeath();
        }
        spawnedEnemies.Clear();
    }

    private void OnDrawGizmos()
    {
        if (summonPosition == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(summonPosition.position, .5f);
    }
}
