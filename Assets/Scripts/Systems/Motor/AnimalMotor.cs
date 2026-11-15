using UnityEngine;
using UnityEngine.AI;

public sealed class AnimalMotor : MonoBehaviour
{
    [SerializeField, Min(0f), Tooltip("Максимальное расстояние до NavMesh при подборе цели движения, в метрах.")]
    private float sampleDistance = 1f;

    private NavMeshAgent agent;
    private NavMeshPath path;

    public bool IsOnNavMesh => isActiveAndEnabled && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
    public float Speed => IsOnNavMesh ? agent.velocity.magnitude : 0f;

    public bool HasActivePath => IsOnNavMesh && (agent.pathPending ||
        (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete &&
         agent.remainingDistance > agent.stoppingDistance));

    /// <summary>Подключает агент и создаёт маршрут для повторного использования при поиске пути.</summary>
    public void Init(NavMeshAgent agent)
    {
        this.agent = agent;
        path = new NavMeshPath();
    }

    /// <summary>Ищет ближайшую точку подходящего NavMesh с учётом типа агента и маски областей.</summary>
    /// <param name="target">Исходная точка поиска.</param>
    /// <param name="position">Найденная точка на NavMesh при успешном поиске.</param>
    public bool TryProjectToNavMesh(Vector3 target, out Vector3 position)
    {
        position = default;
        if (!IsOnNavMesh) return false;

        var filter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        if (!NavMesh.SamplePosition(target, out NavMeshHit hit, sampleDistance, filter)) return false;

        position = hit.position;
        return true;
    }

    /// <summary>Назначает полный маршрут к точке, если она находится за пределами дистанции остановки.</summary>
    /// <returns>Истина, если агенту назначен маршрут.</returns>
    public bool TryMoveTo(Vector3 destination)
    {
        if (!IsOnNavMesh) return false;

        Vector3 offset = destination - agent.nextPosition;
        offset.y = 0f;
        float stoppingDistance = agent.stoppingDistance;
        if (offset.sqrMagnitude <= stoppingDistance * stoppingDistance) return false;

        return agent.CalculatePath(destination, path) &&
               path.status == NavMeshPathStatus.PathComplete &&
               agent.SetPath(path);
    }

    /// <summary>Сбрасывает маршрут активного агента на NavMesh.</summary>
    public void StopMovement()
    {
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.ResetPath();
    }

    /// <summary>Останавливает движение при выключении мотора.</summary>
    private void OnDisable() => StopMovement();
}
