using FMODUnity;
using System.Collections.Generic;
using UnityEngine;

public enum EmitStartingPosition
{
    Self = 0,
    Sky = 1,
}
public abstract class ProjectileSO : ItemSO
{
    [Header("Prefab")]
    [Tooltip("Prefab снаряда, который будет создаваться при использовании способности.")]
    public GameObject prefab;

    [Header("Damage")]
    [Tooltip("Базовый урон снаряда до применения множителей (бафов, крита и т.п.).")]
    [SerializeField] float baseDamage;

    [Tooltip("Дополнительные параметры урона: тип, эффекты и другая логика обработки.")]
    public DamageData damageData;

    [Header("Attack Logic")]
    [Tooltip("ScriptableObject, определяющий как именно снаряд наносит урон (single target, AoE, piercing и т.д.).")]
    public ProjectileAttackSO attackSO;

    [Header("Emission")]
    [Tooltip("Сколько снарядов создаётся за одно использование способности.")]
    public int amountToSpawn = 1;

    [Tooltip("Задержка между созданием снарядов, если их больше одного.")]
    public float spawnDelay = 0.1f;

    [Tooltip("Откуда появляется снаряд: из позиции персонажа, с земли или с неба.")]
    public EmitStartingPosition emitStartingPosition;

    [Header("Movement")]
    [Tooltip("Тип движения снаряда (прямой, самонаводящийся, баллистический и т.д.).")]
    public ProjectileMoveSO moveSO;

    [Tooltip("Скорость движения снаряда.")]
    public float speed = 3f;

    [Tooltip("Максимальное время жизни снаряда в секундах. После этого он уничтожается.")]
    public float lifetime = 10f;

    [Tooltip("Аудио")]
    public EventReference ev_audio;

    public float GetBaseDamage() => baseDamage;

    public abstract bool CanEmit(int level);


    public void CreateProjectile(Vector3 startingPosition, IDamagable target,IAttackSource source ,Vector3 baseDir, float attackMultiplier)
    {

        ProjectileData data = new ProjectileData();
        
        data.target = target;     
        data.speed = speed;
        data.lifetime = lifetime;
        data.moveSO = moveSO;
        data.source = source;   
        data.baseDir = baseDir;

        data.damageData = damageData;
        data.damageData.SetFinalDamage(GetBaseDamage(), attackMultiplier);
        data.ev_audio = ev_audio;

        ProjectilePoolManager.Instance.SpawnProjectile(prefab, startingPosition, Quaternion.identity, data);
      
    }

}
