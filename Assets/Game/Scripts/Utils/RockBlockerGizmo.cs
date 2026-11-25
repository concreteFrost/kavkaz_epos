using UnityEngine;

/// <summary>
/// Выделяет ограничитель скалы полупрозрачной заливкой и контуром.
/// </summary>
[DisallowMultipleComponent]
public sealed class RockBlockerGizmo : MonoBehaviour
{
#if UNITY_EDITOR
    [SerializeField, InspectorName("Цвет обозначения")]
    private Color color = new Color(1f, 0.3f, 0.05f, 1f);

    [SerializeField, Range(0f, 1f), InspectorName("Непрозрачность заливки")]
    private float fillOpacity = 0.12f;

    private void OnDrawGizmos()
    {
        if (!enabled || UnityEditor.SceneView.currentDrawingSceneView == null) return;
        if (!TryGetComponent(out BoxCollider box) || !box.enabled || box.isTrigger) return;

        Color previousColor = Gizmos.color;
        Matrix4x4 previousMatrix = Gizmos.matrix;

        Gizmos.matrix = box.transform.localToWorldMatrix;
        Gizmos.color = new Color(color.r, color.g, color.b, fillOpacity);
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(color.r, color.g, color.b, 1f);
        Gizmos.DrawWireCube(box.center, box.size);

        Gizmos.color = previousColor;
        Gizmos.matrix = previousMatrix;
    }
#endif
}
