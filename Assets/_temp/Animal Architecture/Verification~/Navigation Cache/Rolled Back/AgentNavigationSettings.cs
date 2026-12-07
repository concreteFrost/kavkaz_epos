using UnityEngine;

[System.Serializable]
public class AgentNavigationSettings
{
    [Min(0.01f), Tooltip("Минимальная пауза между проверками пути, в секундах.")]
    public float updateInterval = 0.2f;
    [Min(0f), Tooltip("Дополнительный случайный интервал, распределяющий проверки разных персонажей по кадрам.")]
    public float updateSpread = 0.05f;
    [Min(0.01f), Tooltip("Перемещение персонажа или цели, при котором старый маршрут сразу перепроверяется, в метрах.")]
    public float teleportDistance = 3f;
    [Min(0f), Tooltip("Допустимое горизонтальное смещение точки подхода от цели, в метрах.")]
    public float maxHorizontalOffset = 1f;
    [Min(0f), Tooltip("Допустимая высота цели над точкой подхода, в метрах.")]
    public float maxTargetHeight = 1.5f;
    [Min(0f), Tooltip("Допустимая высота точки подхода над позицией цели, в метрах.")]
    public float maxUpwardOffset = 0.3f;
}
