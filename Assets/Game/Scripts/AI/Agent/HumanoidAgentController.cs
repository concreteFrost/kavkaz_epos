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

    public bool IsOnNavMesh => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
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

        return agent.CalculatePath(destination, path) &&
               path.status == NavMeshPathStatus.PathComplete &&
               agent.SetPath(path);
    }

    /// <summary>Проверяет полный путь к цели и вычисляет его длину без назначения движения.</summary>
    public bool TryGetPathDistance(Vector3 destination, out float distance)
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
        if (!TryGetPathDistance(destination, out distance)) return false;
        if (distance <= agent.stoppingDistance)
        {
            StopAgent();
            return true;
        }
        return agent.SetPath(path);
    }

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
            return true; // ���� ����� �� ������� ��� ���� ������, �������, ��� ������

        // ���������� ����������
        float remaining = agent.remainingDistance;

        // NavMeshAgent ����� �������� Infinity � ��������� �������, ���������
        if (float.IsInfinity(remaining))
            return false;

        // �������, ��� ������, ���� �������� ������ stoppingDistance + tolerance
        return remaining <= agent.stoppingDistance + tolerance;
    }

    public void SetStartJump()
    {
        agent.updatePosition = false;
        //agent.updateRotation = false;
    }

    public void FinishJump()
    {
        // Сначала завершаем переход, затем возвращаем синхронизацию позиции.
        if (agent.isActiveAndEnabled && agent.isOnNavMesh && agent.isOnOffMeshLink)
            agent.CompleteOffMeshLink();

        agent.updatePosition = true;
    }

    #endregion
}
