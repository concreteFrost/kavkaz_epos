﻿using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class GizmoDrawer
{

    /// <summary>Рисует куб с поворотом объекта. Размер задан в мировых единицах, смещение центра — в локальных.</summary>
    public static void DrawWithCube(Color colorToUse, Transform transform, Vector3 size, Vector3 localCenter = default)
    {
        Color previousColor = Gizmos.color;
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(transform.TransformPoint(localCenter), transform.rotation, Vector3.one);

        Gizmos.color = new Color(colorToUse.r, colorToUse.g, colorToUse.b, 0.3f);
        Gizmos.DrawCube(Vector3.zero, size);
        Gizmos.color = new Color(colorToUse.r, colorToUse.g, colorToUse.b, 0.9f);
        Gizmos.DrawWireCube(Vector3.zero, size);

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }

    public static void DrawWithSphere(Color colorToUse, Transform transform, string label, float radius, int fontSize = 30)
    {
        float labelOffset = 1.2f;

        Color gizmoColor = colorToUse;
        Color textColor = colorToUse;
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.3f);
        Gizmos.DrawSphere(transform.position, radius);

#if UNITY_EDITOR
        GUIStyle style = new GUIStyle();
        style.normal.textColor = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.7f);
        style.fontSize = fontSize;
        UnityEditor.Handles.Label(transform.position + Vector3.up * radius * labelOffset, label, style);
#endif
    }

    public static void DrawText(Transform transform, Color gizmoColor,string label, int fontSize=18)
    {
#if UNITY_EDITOR
        GUIStyle style = new GUIStyle();
        style.normal.textColor = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        style.fontSize = fontSize;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 3f, label,style);
#endif
    }


}

