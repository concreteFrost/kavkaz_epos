using System.Collections.Generic;
using UnityEngine;

/// <summary>Хранит точки появления уровня и находит нужную по ключу.</summary>
[AddComponentMenu("Spawn Positions/Spawn Position Manager")]
public class SpawnPositionManager : MonoBehaviour
{
    [Tooltip("Точка для новой игры и переходов, в которых ключ не задан.")]
    [SerializeField] private SpawnPosition defaultPosition;

    private SpawnPosition[] positions;

    public void Init()
    {
        positions = GetComponentsInChildren<SpawnPosition>();
        WarnAboutDuplicateKeys();
    }

    /// <summary>Возвращает точку по ключу или точку по умолчанию. Null — на уровне нет ни одной точки.</summary>
    public SpawnPosition GetSpawnPosition(SpawnPositionSO key)
    {
        if (key == null) return GetDefaultPosition();

        foreach (SpawnPosition position in positions)
        {
            if (position.Key == key) return position;
        }

        Debug.LogWarning($"Точка появления «{key.name}» не найдена на сцене «{gameObject.scene.name}». Используется точка по умолчанию.", this);
        return GetDefaultPosition();
    }

    private SpawnPosition GetDefaultPosition()
    {
        if (defaultPosition != null) return defaultPosition;

        Debug.LogError($"На сцене «{gameObject.scene.name}» не назначена точка появления по умолчанию.", this);
        return positions.Length > 0 ? positions[0] : null;
    }

    private void WarnAboutDuplicateKeys()
    {
        var keys = new HashSet<SpawnPositionSO>();

        foreach (SpawnPosition position in positions)
        {
            if (position.Key != null && !keys.Add(position.Key))
                Debug.LogWarning($"Ключ «{position.Key.name}» назначен нескольким точкам появления. Используется первая.", position);
        }
    }
}
