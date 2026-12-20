using UnityEngine;

/// <summary>Принимает сопровождаемого с соответствующим квестом и завершает доставку.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class QuestFollowerArrivalTrigger : QuestCompletionTrigger
{
    [SerializeField, Tooltip("После входа в триггер животное перестаёт следовать за игроком и шагом идёт к этой точке. Без точки сразу переходит в покой.")]
    private Transform followerFinalDestination;
    [SerializeField, Tooltip("Цвет границ зоны прибытия и финальной точки в окне сцены.")]
    private Color gizmoColor = Color.cyan;
    [SerializeField, Min(0.01f), Tooltip("Размер гизмо финальной точки в окне сцены.")]
    private float destinationGizmoRadius = 0.5f;

    Rigidbody rb;
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }
    private void OnTriggerEnter(Collider other) => TryCompleteArrival(other);
    private void OnTriggerStay(Collider other) => TryCompleteArrival(other);

    private void TryCompleteArrival(Collider other)
    {
        var follower = other.GetComponentInParent<QuestCharacterFollower>();
        var quests = GlobalQuestManager.Instance;
        if (follower == null || !follower.isActiveAndEnabled || !follower.IsFollowing || follower.quest == null ||
            follower.quest != GetQuest() || quests == null) return;

        follower.CompleteFollowing(followerFinalDestination);
        if (!quests.IsQuestCompleted(follower.quest)) Trigger();
    }

    private void OnDrawGizmos()
    {
        Color previousColor = Gizmos.color;
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.identity;
        var area = GetComponent<Collider>();
        Gizmos.color = gizmoColor;
        if (area is BoxCollider box)
        {
            Vector3 scale = box.transform.lossyScale;
            Vector3 size = Vector3.Scale(box.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            GizmoDrawer.DrawWithCube(gizmoColor, box.transform, size, box.center);
        }
        else if (area is SphereCollider sphere)
        {
            Vector3 scale = sphere.transform.lossyScale;
            float radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            Gizmos.DrawWireSphere(sphere.transform.TransformPoint(sphere.center), radius);
        }
        else if (area != null) Gizmos.DrawWireCube(area.bounds.center, area.bounds.size);

        Gizmos.matrix = Matrix4x4.identity;
        if (followerFinalDestination != null)
        {
            Gizmos.DrawLine(area != null ? area.bounds.center : transform.position, followerFinalDestination.position);
            Gizmos.DrawWireSphere(followerFinalDestination.position, destinationGizmoRadius);
            Gizmos.DrawLine(followerFinalDestination.position - Vector3.right * destinationGizmoRadius,
                followerFinalDestination.position + Vector3.right * destinationGizmoRadius);
            Gizmos.DrawLine(followerFinalDestination.position - Vector3.forward * destinationGizmoRadius,
                followerFinalDestination.position + Vector3.forward * destinationGizmoRadius);
        }
        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
