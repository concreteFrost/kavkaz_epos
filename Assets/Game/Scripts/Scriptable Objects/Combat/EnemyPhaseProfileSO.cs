using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

/// <summary>Общие настройки одной фазы без ссылок на персонажей и сцену.</summary>
[MovedFrom(true, sourceNamespace: null, sourceAssembly: "Assembly-CSharp", sourceClassName: "EnemyCombatProfileSO")]
[CreateAssetMenu(fileName = "phase_profile_enemy", menuName = "AI/Enemy Phase Profile")]
public class EnemyPhaseProfileSO : ScriptableObject
{
    [Range(0f, 1f), Tooltip("Уровень агрессии фазы: выше — короче паузы между атаками и реже стрейф.")]
    public float aggression = 0.7f;
    [Range(0f, 1f), Tooltip("Базовый шанс силовой атаки в этой фазе. Повышение шанса после получения урона применяется отдельно.")]
    public float powerAttackChance = 0.35f;
    [Range(0f, 1f), Tooltip("Шанс стоять на месте вместо стрейфа или отступления во время боевой паузы. Выбирается один раз на паузу: 0 — двигаться, 1 — стоять. Длительность пауз зависит от агрессии.")]
    public float stationaryChance = 0.5f;

    [Header("Количество ударов в серии")]
    [Range(1, 10)]
    [Tooltip("Минимальное число ударов обычной серии ИИ.")]
    public int minPunchesCount = 1;

    [Range(1, 10)]
    [Tooltip("Максимальное число ударов обычной серии ИИ, включительно.")]
    public int maxPunchesCount = 4;

    [Tooltip("Необязательная подмена атак. Пустой список использует базовый набор текущего оружия или естественных атак.")]
    public List<AttackSO> overrideAttackSets = new List<AttackSO>();
    [Tooltip("Заклинания с индивидуальными шансами и дистанциями. Остаток шанса до 100% отводится ближнему бою.")]
    public List<EnemyPhaseSpell> spells = new List<EnemyPhaseSpell>();
}

[Serializable]
public class EnemyPhaseSpell
{
    public SpellProjectileSO spell;
    [Range(0f, 1f), Tooltip("Шанс на следующее действие. Ноль отключает заклинание. При сумме выше 100% шансы нормализуются.")]
    public float usageChance = 0.2f;
    [Min(0f), Tooltip("Минимальная дистанция каста в метрах.")]
    public float minCastDistance;
    [Min(0f), Tooltip("Максимальная дистанция каста в метрах. Ноль отключает верхнее ограничение.")]
    public float maxCastDistance;
    public bool IsInRange(float distance) => distance >= minCastDistance && (maxCastDistance <= 0f || distance <= maxCastDistance);
}

[Serializable]
public class EnemyPhaseSpecialAction
{
    public string debugName;
    [Tooltip("Исполнитель специального действия этой фазы.")]
    public BaseAISpecialMove specialMove;
    [Min(0f)] public float minCooldown;
    [Min(0f)] public float maxCooldown;
    public bool canRepeat = true;
}

[Serializable]
public class EnemyPhaseEntry
{
    public string debugName;
    [Tooltip("Настройки одной фазы: агрессия, движение, атаки и магия.")]
    public EnemyPhaseProfileSO profile;
    [Range(0f, 1f), Tooltip("Доля здоровья для входа в фазу. Первая фаза активируется сразу, остальные — последовательно.")]
    public float maxActivationValue = 1f;
    [Tooltip("Необязательные специальные действия этой фазы с прямыми ссылками на исполнителей.")]
    public List<EnemyPhaseSpecialAction> specialActions = new List<EnemyPhaseSpecialAction>();
}

[Serializable]
public class EnemyPhaseConfiguration
{
    [Tooltip("Последовательность фаз персонажа. Каждая запись содержит профиль и собственные специальные действия.")]
    public List<EnemyPhaseEntry> phases = new List<EnemyPhaseEntry>();
}
