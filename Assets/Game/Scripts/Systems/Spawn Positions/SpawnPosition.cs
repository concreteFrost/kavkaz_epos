using UnityEngine;

/// <summary>Точка появления игрока на уровне.</summary>
[AddComponentMenu("Spawn Positions/Spawn Position")]
public class SpawnPosition : MonoBehaviour
{
    private const float GIZMO_RADIUS = 0.5f;

    [Tooltip("Ключ, по которому переходы находят эту точку. Можно не задавать для точки по умолчанию.")]
    [SerializeField] private SpawnPositionSO key;

    public SpawnPositionSO Key => key;
    public Vector3 Position => transform.position;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(transform.position, GIZMO_RADIUS);
    }
}
