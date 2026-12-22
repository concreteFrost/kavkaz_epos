using UnityEngine;
using UnityEngine.AI;


public class AgentController : IAINavigation
{
    public NavMeshAgent agent;
    public int AgentTypeId => agent.agentTypeID;
    public bool HasCompletePath(Vector3 from, Vector3 destination) => NavAgentUtils.HasCompletePath(from, destination, AgentTypeId);
    private NavMeshPath path;
    private const int InitialPathCornerCapacity = 16;
    private Vector3[] pathCorners;

    // Интервал, в течение которого назначенный путь переиспользуется без перерасчёта.
    private const float RepathInterval = 0.25f;
    private float nextRepathTime;
    private Vector3 cachedDestination;
    private float nextReachabilityCheckTime;
    private Vector3 reachabilityDestination;
    private bool cachedReachable;
    private float cachedPathDistance;

    public bool IsOnNavMesh => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
    public bool IsOnLink => agent != null && agent.isActiveAndEnabled && agent.isOnOffMeshLink;
    public Vector3 Velocity => IsOnNavMesh ? agent.velocity : Vector3.zero;
    public Vector3 DesiredVelocity => IsOnNavMesh ? agent.desiredVelocity : Vector3.zero;
    public float Speed => Velocity.magnitude;
    public float MoveSpeed => agent.speed;
    public bool HasActivePath => IsOnNavMesh && (agent.pathPending ||
        (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete &&
         agent.remainingDistance > agent.stoppingDistance));

    public AgentController(NavMeshAgent agent, bool autoTraverseOffMeshLink = false)
    {
        this.agent = agent;
        path = new NavMeshPath();
        agent.updatePosition = true;
        agent.updateRotation = false;
        agent.angularSpeed = 0f;
        agent.acceleration = 80f;
        agent.stoppingDistance = 0.8f;
        agent.autoBraking = true;

        agent.obstacleAvoidanceType =
            ObstacleAvoidanceType.LowQualityObstacleAvoidance;

        agent.avoidancePriority = Random.Range(0, 99);

        agent.autoTraverseOffMeshLink = autoTraverseOffMeshLink;
    }

    #region Agent Control

    public void EnableAgent()
    {
        agent.enabled = true;
        if (IsOnNavMesh) agent.ResetPath();

    }

    public void DisableAgent()
    {
        if (IsOnNavMesh) agent.ResetPath();
        agent.enabled = false;
    }
    public void StopAgent()
    {
        if (!IsOnNavMesh) return;

        agent.ResetPath();

    }

    public void SendAgentToPosition(Vector3 dir)
    {
        if (!IsOnNavMesh) return;

        InvalidatePathCache();
        agent.SetDestination(dir);
    }

    public void MoveAgentToPosition(Vector3 dir)
    {
        if (!IsOnNavMesh) return;

        agent.Move(dir);
    }

    public void ResetAgent()
    {
        if (!IsOnNavMesh) return;

        agent.ResetPath();
    }

    public bool CanMoveDirectly(Vector3 destination)
    {
        return IsOnNavMesh && !agent.Raycast(destination, out _);
    }

    public bool IsOnBakedArea()
    {
        NavMeshHit hit;
        float checkDistance = 2f;
        return NavMesh.SamplePosition(agent.transform.position, out hit, checkDistance, NavMesh.AllAreas);
    }

    /// <summary>Ищет точку на NavMesh с учётом типа агента и разрешённых областей.</summary>
    public bool TryProjectToNavMesh(Vector3 target, float sampleDistance, out Vector3 position)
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

    /// <summary>Назначает полный маршрут к точке за пределами дистанции остановки.</summary>
    public bool TryMoveTo(Vector3 destination)
    {
        if (!IsOnNavMesh) return false;

        Vector3 offset = destination - agent.nextPosition;
        offset.y = 0f;
        float stoppingDistance = agent.stoppingDistance;
        if (offset.sqrMagnitude <= stoppingDistance * stoppingDistance) return false;
        if (CanUseCachedPath(destination)) return true;

        return agent.CalculatePath(destination, path) &&
               path.status == NavMeshPathStatus.PathComplete &&
               AssignPath(destination);
    }

    /// <summary>Проверяет полный путь к цели без назначения движения; результат переиспользуется в пределах интервала перерасчёта.</summary>
    public bool TryGetPathDistance(Vector3 destination, out float distance)
    {
        distance = 0f;
        if (!IsOnNavMesh) return false;

        if (Time.time < nextReachabilityCheckTime &&
            IsNearCachedDestination(destination, reachabilityDestination))
        {
            distance = cachedPathDistance;
            return cachedReachable;
        }

        return CalculateAndCachePathDistance(destination, out distance);
    }

    /// <summary>Всегда строит путь в буфер и запоминает результат для проверок достижимости.</summary>
    private bool CalculateAndCachePathDistance(Vector3 destination, out float distance)
    {
        cachedReachable = CalculatePathDistance(destination, out distance);
        cachedPathDistance = distance;
        reachabilityDestination = destination;
        nextReachabilityCheckTime = Time.time + RepathInterval;
        return cachedReachable;
    }

    private bool CalculatePathDistance(Vector3 destination, out float distance)
    {
        distance = 0f;
        if (!IsOnNavMesh || !agent.CalculatePath(destination, path) || path.status != NavMeshPathStatus.PathComplete)
            return false;

        if (pathCorners == null || pathCorners.Length < 2)
            pathCorners = new Vector3[InitialPathCornerCapacity];
        int count = path.GetCornersNonAlloc(pathCorners);
        while (count >= pathCorners.Length)
        {
            System.Array.Resize(ref pathCorners, pathCorners.Length * 2);
            count = path.GetCornersNonAlloc(pathCorners);
        }

        // Если буфер оказался мал, сохраняем полный набор углов для следующих запросов.
        if (count == 0)
        {
            Vector3[] completeCorners = path.corners;
            if (completeCorners.Length > 0)
            {
                pathCorners = completeCorners;
                count = pathCorners.Length;
            }
        }

        for (int i = 1; i < count; i++)
            distance += Vector3.Distance(pathCorners[i - 1], pathCorners[i]);
        return true;
    }

    /// <summary>Назначает проверенный маршрут и возвращает его длину, включая путь внутри дистанции остановки.</summary>
    public bool TryMoveTo(Vector3 destination, out float distance)
    {
        bool useCachedPath = CanUseCachedPath(destination) && !float.IsInfinity(agent.remainingDistance);
        if (useCachedPath)
            distance = agent.remainingDistance;
        else if (!CalculateAndCachePathDistance(destination, out distance))
            return false;

        if (distance <= agent.stoppingDistance)
        {
            StopAgent();
            return true;
        }
        return useCachedPath || AssignPath(destination);
    }

    /// <summary>Разрешает переиспользовать назначенный путь, пока он актуален, а цель сместилась не дальше дистанции остановки.</summary>
    private bool CanUseCachedPath(Vector3 destination)
    {
        if (!IsOnNavMesh || Time.time >= nextRepathTime) return false;
        if (agent.pathPending || !agent.hasPath || agent.isPathStale ||
            agent.pathStatus != NavMeshPathStatus.PathComplete)
            return false;

        return IsNearCachedDestination(destination, cachedDestination);
    }

    private bool IsNearCachedDestination(Vector3 destination, Vector3 cached)
    {
        float threshold = agent.stoppingDistance;
        return (destination - cached).sqrMagnitude <= threshold * threshold;
    }

    private bool AssignPath(Vector3 destination)
    {
        if (!agent.SetPath(path)) return false;

        cachedDestination = destination;
        nextRepathTime = Time.time + RepathInterval;
        return true;
    }

    private void InvalidatePathCache() => nextRepathTime = 0f;

    public void SetSpeed(float speed)
    {
        agent.speed = speed;
    }

    public void SetStopped(bool stopped)
    {
        if (IsOnNavMesh && agent.isStopped != stopped)
            agent.isStopped = stopped;
    }

    public void ToggleUpdatePosition(bool update)
    {
        agent.updatePosition = update;
    }

    public bool HasReachedDestination(float tolerance = 0.1f)
    {

        if (!IsOnNavMesh) return true;
        if (agent.pathPending) return false;

        if (!agent.hasPath)
            return true; // если агент не активен или путь пустой, считаем, что достиг

        // оставшееся расстояние
        float remaining = agent.remainingDistance;

        // NavMeshAgent может выдавать Infinity в некоторых случаях, проверяем
        if (float.IsInfinity(remaining))
            return false;

        // считаем, что достиг, если осталось меньше stoppingDistance + tolerance
        return remaining <= agent.stoppingDistance + tolerance;
    }

    /// <summary>Отвязывает модель от агента и сразу освобождает линк, чтобы следующий персонаж не ждал приземления.</summary>
    public void StartJump()
    {
        agent.updatePosition = false;
        if (IsOnLink) agent.CompleteOffMeshLink();
    }

    /// <summary>Удерживает агента в точке приземления, пока модель летит.</summary>
    public void HoldLandingPosition(Vector3 position)
    {
        if (IsOnNavMesh) agent.nextPosition = position;
    }

    public void FinishJump()
    {
        agent.updatePosition = true;
    }

    #endregion
}
