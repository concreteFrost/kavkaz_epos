using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;

/// <summary>
/// Строит в редакторе ленту воды с метровой развёрткой вдоль открытого русла.
/// </summary>
public static class RiverMeshBuilder
{
    private const float MinimumLength = 0.001f;
    internal const int MaximumSegments = 32766;

    public static Mesh Build(SplineContainer source, int splineIndex, float width, int segments,
        float heightOffset, Vector3 origin)
    {
        if (source == null || splineIndex < 0 || splineIndex >= source.Splines.Count)
            throw new ArgumentException("Выберите существующую кривую русла.");
        Spline spline = source.Splines[splineIndex];
        if (spline.Count < 2 || spline.Closed)
            throw new ArgumentException("Русло должно быть открытой кривой хотя бы с двумя узлами.");
        if (!float.IsFinite(width) || width <= MinimumLength || !float.IsFinite(heightOffset)
            || segments < 1 || segments > MaximumSegments)
            throw new ArgumentException($"Ширина должна быть положительной, число сегментов — от 1 до {MaximumSegments}.");

        int vertexCount = (segments + 1) * 2;
        var vertices = new Vector3[vertexCount];
        var normals = new Vector3[vertexCount];
        var tangents = new Vector4[vertexCount];
        var uv = new Vector2[vertexCount];
        var triangles = new int[segments * 6];
        Vector3 previousCenter = default;
        float distance = 0f;

        for (int i = 0; i <= segments; i++)
        {
            if (!source.Evaluate(splineIndex, (float)i / segments, out var position, out var direction, out _))
                throw new ArgumentException("Не удалось вычислить форму русла.");
            Vector3 center = (Vector3)position + Vector3.up * heightOffset;
            Vector3 forward = ((Vector3)direction).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < MinimumLength * MinimumLength)
                throw new ArgumentException("В русле есть вертикальный участок или вырожденный узел. Исправьте кривую.");
            right.Normalize();
            Vector3 normal = Vector3.Cross(forward, right).normalized;
            if (i > 0)
            {
                float step = Vector3.Distance(previousCenter, center);
                if (step < MinimumLength)
                    throw new ArgumentException("В русле есть совпадающие точки. Исправьте кривую или уменьшите число сегментов.");
                distance += step;
            }
            previousCenter = center;
            int leftIndex = i * 2;
            vertices[leftIndex] = center - right * (width * 0.5f) - origin;
            vertices[leftIndex + 1] = center + right * (width * 0.5f) - origin;
            normals[leftIndex] = normals[leftIndex + 1] = normal;
            tangents[leftIndex] = tangents[leftIndex + 1] = new Vector4(right.x, right.y, right.z, -1f);
            uv[leftIndex] = new Vector2(0f, distance);
            uv[leftIndex + 1] = new Vector2(width, distance);
            if (i == segments) continue;

            int triangle = i * 6;
            triangles[triangle] = leftIndex;
            triangles[triangle + 1] = leftIndex + 2;
            triangles[triangle + 2] = leftIndex + 1;
            triangles[triangle + 3] = leftIndex + 1;
            triangles[triangle + 4] = leftIndex + 2;
            triangles[triangle + 5] = leftIndex + 3;
        }

        // На широком повороте берега могут пересечься: в этом случае нужна новая триангуляция контура.
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 face = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]],
                vertices[triangles[i + 2]] - vertices[triangles[i]]);
            if (face.y <= 0f)
                return RiverSurfaceTriangulator.Build(vertices, normals, tangents, uv);
        }

        var mesh = new Mesh { name = "River Surface", indexFormat = IndexFormat.UInt16 };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.tangents = tangents;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }
}
