using UnityEngine;
using UnityEngine.AI;

/// <summary>Хранит один результат навигации персонажа, включая неудачные запросы и точку подхода к цели вне NavMesh.</summary>
public class AgentPathCache
{
    private const int InitialCornerCapacity = 16;
    private readonly NavMeshAgent agent;
    private readonly AgentNavigationSettings settings;
    private Vector3[] corners = new Vector3[InitialCornerCapacity];
    private Vector3 source;
    private Vector3 target;
    private int agentType;
    private int areaMask;
    private float nextUpdate;
    private bool hasResult;
    private bool reachable;

    public NavMeshPath Path { get; } = new NavMeshPath();
    public Vector3 ApproachPosition { get; private set; }
    public float PathLength { get; private set; }
    public float Distance { get; private set; }
    public int Revision { get; private set; }

    public AgentPathCache(NavMeshAgent agent, AgentNavigationSettings settings)
    {
        this.agent = agent;
        this.settings = settings;
    }

    public void Invalidate() => hasResult = false;

    public bool TryGetPath(Vector3 destination, bool allowTargetMovement = true)
    {
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            Invalidate();
            return false;
        }

        float teleportDistance = Mathf.Max(0f, settings.teleportDistance);
        float threshold = teleportDistance * teleportDistance;
        float targetThreshold = allowTargetMovement ? threshold : 0f;
        bool moved = (agent.nextPosition - source).sqrMagnitude > threshold ||
                     (destination - target).sqrMagnitude > targetThreshold;
        if (hasResult && Time.time < nextUpdate && !moved &&
            agentType == agent.agentTypeID && areaMask == agent.areaMask)
            return reachable;

        source = agent.nextPosition;
        target = destination;
        agentType = agent.agentTypeID;
        areaMask = agent.areaMask;
        nextUpdate = Time.time + Mathf.Max(0f, settings.updateInterval) +
            Random.Range(0f, Mathf.Max(0f, settings.updateSpread));
        hasResult = true;
        Revision++;
        PathLength = 0f;
        Distance = 0f;
        reachable = CalculatePath();
        return reachable;
    }

    private bool CalculatePath()
    {
        float horizontal = Mathf.Max(0f, settings.maxHorizontalOffset);
        float vertical = Mathf.Max(Mathf.Max(0f, settings.maxTargetHeight), settings.maxUpwardOffset);
        float radius = Mathf.Sqrt(horizontal * horizontal + vertical * vertical);
        var filter = new NavMeshQueryFilter { agentTypeID = agentType, areaMask = areaMask };
        if (!NavMesh.SamplePosition(target, out NavMeshHit hit, radius, filter) || !CanApproach(hit.position))
            return false;

        if (!agent.CalculatePath(hit.position, Path)) return false;
        int count = ReadCorners();
        if (count == 0) return false;
        if (Path.status == NavMeshPathStatus.PathPartial)
        {
            // Доступный край может быть ближе к цели, чем ближайший недоступный остров NavMesh.
            if (count == 0 || !CanApproach(corners[count - 1])) return false;
            Vector3 endpoint = corners[count - 1];
            if (!agent.CalculatePath(endpoint, Path) || Path.status != NavMeshPathStatus.PathComplete)
                return false;
            count = ReadCorners();
            if (count == 0) return false;
            ApproachPosition = endpoint;
        }
        else
        {
            if (Path.status != NavMeshPathStatus.PathComplete) return false;
            ApproachPosition = hit.position;
        }

        for (int i = 1; i < count; i++)
            PathLength += Vector3.Distance(corners[i - 1], corners[i]);
        // Дистанция до реальной цели сохраняется: проекция не делает игрока ближе для проверок боя.
        Distance = PathLength + Vector3.Distance(ApproachPosition, target);
        return true;
    }

    private bool CanApproach(Vector3 position)
    {
        Vector3 offset = target - position;
        if (offset.y > Mathf.Max(0f, settings.maxTargetHeight) ||
            -offset.y > Mathf.Max(0f, settings.maxUpwardOffset)) return false;
        offset.y = 0f;
        float horizontal = Mathf.Max(0f, settings.maxHorizontalOffset);
        return offset.sqrMagnitude <= horizontal * horizontal;
    }

    private int ReadCorners()
    {
        int count = Path.GetCornersNonAlloc(corners);
        while (count >= corners.Length)
        {
            System.Array.Resize(ref corners, corners.Length * 2);
            count = Path.GetCornersNonAlloc(corners);
        }
        // Unity может вернуть ноль при недостаточном буфере. Полный массив сохраняется для следующих проверок.
        if (count == 0)
        {
            Vector3[] completeCorners = Path.corners;
            if (completeCorners.Length > 0)
            {
                corners = completeCorners;
                count = corners.Length;
            }
        }
        return count;
    }
}
