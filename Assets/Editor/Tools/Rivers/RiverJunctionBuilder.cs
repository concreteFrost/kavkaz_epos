using System;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Параметры одной открытой кривой русла для построения развилки.
/// </summary>
[Serializable]
public struct RiverSplineSection
{
    public SplineContainer source;
    public int splineIndex;
    public float width;
    public int segments;
}

/// <summary>
/// Объединяет один вход и два выхода в общую поверхность и подготавливает плавное течение в редакторе.
/// </summary>
public static class RiverJunctionBuilder
{
    private const float PositionTolerance = 0.001f;

    public static Mesh Build(RiverSplineSection incoming, RiverSplineSection firstExit, RiverSplineSection secondExit,
        float transitionLength, float joinTolerance, float heightOffset, Vector3 origin)
    {
        ValidateSection(incoming);
        ValidateSection(firstExit);
        ValidateSection(secondExit);
        if (SameSpline(incoming, firstExit) || SameSpline(incoming, secondExit) || SameSpline(firstExit, secondExit))
            throw new ArgumentException("Для развилки нужны три разные открытые кривые.");
        if (!float.IsFinite(transitionLength) || transitionLength <= PositionTolerance
            || !float.IsFinite(joinTolerance) || joinTolerance < 0)
            throw new ArgumentException("Длина перехода течения должна быть положительной, допуск стыковки — неотрицательным.");
        Vector3 joint = (Vector3)incoming.source.EvaluatePosition(incoming.splineIndex, 1);
        float tolerance = Mathf.Min(joinTolerance, Mathf.Min(incoming.width, Mathf.Min(firstExit.width, secondExit.width)) * 0.25f);
        if (Vector3.Distance(joint, (Vector3)firstExit.source.EvaluatePosition(firstExit.splineIndex, 0)) > tolerance
            || Vector3.Distance(joint, (Vector3)secondExit.source.EvaluatePosition(secondExit.splineIndex, 0)) > tolerance)
            throw new ArgumentException("Конец входящей кривой и начала двух выходящих должны совпадать по положению и высоте в пределах допуска стыковки.");

        var surfaces = new Mesh[3];
        Mesh combined = null;
        try
        {
            RiverSplineSection[] sections = { incoming, firstExit, secondExit };
            var paths = new RiverFlowPath[sections.Length];
            int vertexBudget = 0;
            int indexBudget = 0;
            float outgoingOffset = 0;
            for (int i = 0; i < sections.Length; i++)
            {
                RiverSplineSection section = sections[i];
                // Часть заданного бюджета нужна общим вершинам узла, а не только берегам трёх отдельных лент.
                int contourSegments = Math.Max(1, section.segments - 1);
                surfaces[i] = RiverMeshBuilder.Build(section.source, section.splineIndex, section.width, contourSegments, heightOffset, origin);
                paths[i] = SamplePath(section, heightOffset, origin, i == 0 ? 0 : outgoingOffset);
                if (i == 0) outgoingOffset = paths[0].Distances[paths[0].Distances.Length - 1];
                else
                {
                    Vector2[] uv = surfaces[i].uv;
                    for (int j = 0; j < uv.Length; j++) uv[j].y += outgoingOffset;
                    surfaces[i].uv = uv;
                }
                vertexBudget += (section.segments + 1) * 2;
                indexBudget += section.segments * 6;
            }
            combined = RiverSurfaceTriangulator.Combine(surfaces, vertexBudget, indexBudget);
            joint += Vector3.up * heightOffset - origin;
            RiverJunctionFlow.Apply(combined, paths, joint, transitionLength, vertexBudget, indexBudget);
            combined.name = "River Junction";
            return combined;
        }
        catch
        {
            if (combined != null) UnityEngine.Object.DestroyImmediate(combined);
            throw;
        }
        finally
        {
            foreach (Mesh surface in surfaces)
                if (surface != null) UnityEngine.Object.DestroyImmediate(surface);
        }
    }

    private static RiverFlowPath SamplePath(RiverSplineSection section, float heightOffset, Vector3 origin, float distanceOffset)
    {
        int count = section.segments + 1;
        var path = new RiverFlowPath { Points = new Vector3[count], Directions = new Vector3[count], Distances = new float[count], Width = section.width };
        path.Distances[0] = distanceOffset;
        for (int i = 0; i < count; i++)
        {
            section.source.Evaluate(section.splineIndex, (float)i / section.segments, out var position, out var direction, out _);
            path.Points[i] = (Vector3)position + Vector3.up * heightOffset - origin;
            path.Directions[i] = ((Vector3)direction).normalized;
            if (i > 0) path.Distances[i] = path.Distances[i - 1] + Vector3.Distance(path.Points[i - 1], path.Points[i]);
        }
        return path;
    }

    private static bool SameSpline(RiverSplineSection a, RiverSplineSection b) => a.source == b.source && a.splineIndex == b.splineIndex;

    private static void ValidateSection(RiverSplineSection section)
    {
        if (section.source == null || section.splineIndex < 0 || section.splineIndex >= section.source.Splines.Count)
            throw new ArgumentException("Назначьте существующую кривую каждому из трёх русел.");
        Spline spline = section.source.Splines[section.splineIndex];
        if (spline.Closed || spline.Count < 2)
            throw new ArgumentException("Каждое русло развилки должно быть открытой кривой хотя бы с двумя узлами.");
        if (!float.IsFinite(section.width) || section.width <= PositionTolerance || section.segments < 1 || section.segments > RiverMeshBuilder.MaximumSegments)
            throw new ArgumentException($"Укажите положительную ширину и число сегментов от 1 до {RiverMeshBuilder.MaximumSegments} для каждого русла.");
    }
}
