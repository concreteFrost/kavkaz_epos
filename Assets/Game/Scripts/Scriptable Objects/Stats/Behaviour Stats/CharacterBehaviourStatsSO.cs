using UnityEngine;

/// <summary>Общие настройки поведения персонажа. Атаки, магия и темп боя задаются профилем фазы.</summary>
[CreateAssetMenu(fileName = "Character Behaviour Stats", menuName = ScriptablePaths.CHARACTER_BEHAVIOUR_STATS_PATH + "/Character Behaviour Stats")]
public class CharacterBehaviourStatsSO : ScriptableObject
{
    [Header("Покой")]
    [Tooltip("Минимальная длительность покоя, в секундах.")]
    [Range(3, 6)]
    public int minIdleStationary;

    [Tooltip("Максимальная длительность покоя, в секундах.")]
    [Range(6, 20)]
    public int maxIdleStationary;

    [Header("Патрулирование")]
    [Tooltip("Радиус выбора точки прогулки, в метрах. Центр поиска определяется состоянием патрулирования.")]
    public float maxDestiantionRadius = 10f;

    [Tooltip("Порог числа успешных прогулок: после его превышения следующая прогулка ведёт к исходной позиции.")]
    public int maxPatrolAttempts = 3;

    [Header("Преследование")]
    [Tooltip("Время непрерывного отсутствия видимости цели, после которого персонаж возвращается к патрулированию, в секундах.")]
    public float maxLostTargetTimer = 10f;

    [Tooltip("Дистанция до цели, при достижении которой персонаж прекращает преследование и возвращается к исходной позиции, в метрах.")]
    public float maxChaseDistance = 17f;

    [Header("Переходы между преследованием и боем")]
    [Tooltip("Дистанция входа в бой при видимой и достижимой цели, в метрах. Должна быть меньше дистанции выхода из боя.")]
    public float fromChaseToCombatDistance = 10f;

    [Tooltip("Дистанция выхода из боя в преследование, в метрах. Должна быть больше дистанции входа в бой.")]
    public float maxDistanceInCombat = 8f;

    [Header("Уклонение")]
    [Tooltip("Начальный шанс уклонения от 0 до 1.")]
    [Range(0f, 1f)]
    public float initialDodgeChance = 0.2f;

    [Tooltip("Прибавка к шансу уклонения после получения урона.")]
    public float dodgeChanceMultiplier = 0.15f;

    [Header("Стрейф")]
    [Tooltip("Максимальная дистанция до цели для сохранения состояния стрейфа, в метрах.")]
    public float maxTargetDistanceInStrafe = 10f;

    [Header("Ожидание недостижимой цели")]
    [Tooltip("Предельное время ожидания недостижимой цели до возвращения к исходной позиции, в секундах. В состоянии ожидания мага отсчитывается только вне видимости цели.")]
    public float maxWaitTimer = 7f;

    [Tooltip("Шанс сменить позицию при очередной проверке в состоянии ожидания цели.")]
    [Range(0f, 1f)]
    public float willMoveChance = 0.25f;

    [Tooltip("Минимальная пауза между проверками смены позиции, в секундах.")]
    public float minRepositionCooldown = 2f;

    [Tooltip("Максимальная пауза между проверками смены позиции, в секундах.")]
    public float maxRepositionCooldown = 4f;
}
