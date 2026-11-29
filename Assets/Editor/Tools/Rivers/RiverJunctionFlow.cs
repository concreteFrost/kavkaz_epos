using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Сохраняет выборки одной кривой русла на время подготовки течения в редакторе.
/// </summary>
internal sealed class RiverFlowPath
{
    public Vector3[] Points;
    public Vector3[] Directions;
    public float[] Distances;
    public float Width;
}

/// <summary>
/// Подготавливает направление течения на общей поверхности развилки без расчётов в игре.
/// </summary>
internal static class RiverJunctionFlow
{
    private const float PositionTolerance = 0.001f;
    private const float SquaredTolerance = PositionTolerance * PositionTolerance;
    private const double BarycentricTolerance = 0.0000001;

    public static void Apply(Mesh mesh, IReadOnlyList<RiverFlowPath> paths, Vector3 joint,
        float transitionLength, int vertexBudget, int indexBudget)
    {
        var positions = new List<Vector3>(mesh.vertices);
        var normals = new List<Vector3>(mesh.normals);
        var triangles = new List<int>(mesh.triangles);
        if (!InsertPoint(joint, positions, normals, triangles, vertexBudget, indexBudget))
            throw new ArgumentException("Для узла развилки не хватает геометрии. Увеличьте число сегментов русел.");
        var supports = new List<Vector3>();
        foreach (RiverFlowPath path in paths)
        {
            for (int i = 0; i < path.Points.Length; i++)
            {
                Vector3 delta = path.Points[i] - joint;
                delta.y = 0;
                if (delta.sqrMagnitude > transitionLength * transitionLength) continue;
                Vector3 right = Vector3.Cross(Vector3.up, path.Directions[i]).normalized;
                supports.Add(path.Points[i]);
                supports.Add(path.Points[i] - right * (path.Width * 0.25f));
                supports.Add(path.Points[i] + right * (path.Width * 0.25f));
            }
        }
        supports.Sort((a, b) => (a - joint).sqrMagnitude.CompareTo((b - joint).sqrMagnitude));
        foreach (Vector3 point in supports)
        {
            if (positions.Count >= vertexBudget || triangles.Count + 6 > indexBudget) break;
            InsertPoint(point, positions, normals, triangles, vertexBudget, indexBudget);
        }

        var tangents = new Vector4[positions.Count];
        var uv = new Vector2[positions.Count];
        for (int i = 0; i < positions.Count; i++)
        {
            Evaluate(paths, positions[i], transitionLength, out Vector3 flow, out float distance);
            Vector3 tangent = Vector3.Cross(normals[i], Vector3.ProjectOnPlane(flow, normals[i]));
            tangents[i] = new Vector4(tangent.x, tangent.y, tangent.z, -1);
            uv[i] = new Vector2(positions[i].x, distance);
        }
        mesh.Clear();
        mesh.indexFormat = positions.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.tangents = tangents;
        mesh.uv = uv;
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    private static void Evaluate(IReadOnlyList<RiverFlowPath> paths, Vector3 position, float transitionLength,
        out Vector3 flow, out float distance)
    {
        flow = Vector3.zero;
        distance = 0;
        float totalWeight = 0;
        float closestDistance = float.PositiveInfinity;
        Vector3 closestFlow = Vector3.zero;
        float closestPathDistance = 0;
        foreach (RiverFlowPath path in paths)
        {
            float best = float.PositiveInfinity;
            Vector3 direction = Vector3.zero;
            float pathDistance = 0;
            for (int i = 1; i < path.Points.Length; i++)
            {
                Vector3 a = path.Points[i - 1];
                Vector3 delta = path.Points[i] - a;
                delta.y = 0;
                float t = Mathf.Clamp01(Vector3.Dot(new Vector3(position.x - a.x, 0, position.z - a.z), delta)
                    / Mathf.Max(delta.sqrMagnitude, SquaredTolerance));
                Vector3 toPoint = position - Vector3.Lerp(a, path.Points[i], t);
                float squared = toPoint.x * toPoint.x + toPoint.z * toPoint.z;
                if (squared >= best) continue;
                best = squared;
                direction = Vector3.Lerp(path.Directions[i - 1], path.Directions[i], t).normalized;
                pathDistance = Mathf.Lerp(path.Distances[i - 1], path.Distances[i], t);
            }
            if (best < closestDistance) { closestDistance = best; closestFlow = direction; closestPathDistance = pathDistance; }
            float radius = path.Width * 0.5f + transitionLength;
            float weight = Mathf.Max(0, 1 - best / (radius * radius));
            weight *= weight;
            flow += direction * weight;
            distance += pathDistance * weight;
            totalWeight += weight;
        }
        if (totalWeight > SquaredTolerance) { flow /= totalWeight; distance /= totalWeight; }
        else { flow = closestFlow; distance = closestPathDistance; }
    }

    private static bool InsertPoint(Vector3 point, List<Vector3> positions, List<Vector3> normals,
        List<int> triangles, int vertexBudget, int indexBudget)
    {
        foreach (Vector3 existing in positions)
            if (SquaredDistanceXZ(existing, point) <= SquaredTolerance) return true;
        for (int i = 0; i < triangles.Count; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            double area = Cross(positions[a], positions[b], positions[c]);
            if (Math.Abs(area) <= SquaredTolerance) continue;
            double wa = Cross(point, positions[b], positions[c]) / area;
            double wb = Cross(positions[a], point, positions[c]) / area;
            double wc = 1 - wa - wb;
            if (wa < -BarycentricTolerance || wb < -BarycentricTolerance || wc < -BarycentricTolerance) continue;
            int[] corners = { a, b, c };
            for (int edge = 0; edge < corners.Length; edge++)
            {
                int start = corners[edge], end = corners[(edge + 1) % corners.Length];
                Vector3 delta = positions[end] - positions[start];
                Vector3 horizontal = new Vector3(delta.x, 0, delta.z);
                float t = Mathf.Clamp01(Vector3.Dot(new Vector3(point.x - positions[start].x, 0, point.z - positions[start].z), horizontal)
                    / Mathf.Max(horizontal.sqrMagnitude, SquaredTolerance));
                Vector3 projected = Vector3.Lerp(positions[start], positions[end], t);
                if (SquaredDistanceXZ(projected, point) > SquaredTolerance) continue;
                foreach (Vector3 existing in positions)
                    if (SquaredDistanceXZ(existing, projected) <= SquaredTolerance) return true;
                return InsertOnEdge(start, end, projected, Vector3.Lerp(normals[start], normals[end], t).normalized,
                    positions, normals, triangles, vertexBudget, indexBudget);
            }
            if (positions.Count >= vertexBudget || triangles.Count + 6 > indexBudget) return false;
            Vector3 insertedPosition = positions[a] * (float)wa + positions[b] * (float)wb + positions[c] * (float)wc;
            if (Cross(positions[a], positions[b], insertedPosition) >= 0
                || Cross(positions[b], positions[c], insertedPosition) >= 0
                || Cross(positions[c], positions[a], insertedPosition) >= 0
                || !FacesUp(positions[a], positions[b], insertedPosition)
                || !FacesUp(positions[b], positions[c], insertedPosition)
                || !FacesUp(positions[c], positions[a], insertedPosition)) return false;
            int inserted = positions.Count;
            positions.Add(insertedPosition);
            normals.Add((normals[a] * (float)wa + normals[b] * (float)wb + normals[c] * (float)wc).normalized);
            triangles[i] = a; triangles[i + 1] = b; triangles[i + 2] = inserted;
            triangles.Add(b); triangles.Add(c); triangles.Add(inserted);
            triangles.Add(c); triangles.Add(a); triangles.Add(inserted);
            return true;
        }
        return false;
    }

    private static bool InsertOnEdge(int a, int b, Vector3 point, Vector3 normal, List<Vector3> positions,
        List<Vector3> normals, List<int> triangles, int vertexBudget, int indexBudget)
    {
        var faces = new List<(int index, int start, int end, int third)>();
        for (int i = 0; i < triangles.Count; i += 3)
            for (int j = 0; j < 3; j++)
            {
                int start = triangles[i + j], end = triangles[i + (j + 1) % 3];
                if ((start == a && end == b) || (start == b && end == a))
                    faces.Add((i, start, end, triangles[i + (j + 2) % 3]));
            }
        if (faces.Count == 0 || positions.Count >= vertexBudget || triangles.Count + faces.Count * 3 > indexBudget) return false;
        if (faces.Count > 2) throw new ArgumentException("У поверхности развилки обнаружено ребро с несколькими наложенными гранями.");
        foreach (var face in faces)
            if (Cross(positions[face.start], point, positions[face.third]) >= 0
                || Cross(point, positions[face.end], positions[face.third]) >= 0
                || !FacesUp(positions[face.start], point, positions[face.third])
                || !FacesUp(point, positions[face.end], positions[face.third])) return false;
        int inserted = positions.Count;
        positions.Add(point);
        normals.Add(normal);
        foreach (var face in faces)
        {
            triangles[face.index] = face.start;
            triangles[face.index + 1] = inserted;
            triangles[face.index + 2] = face.third;
            triangles.Add(inserted); triangles.Add(face.end); triangles.Add(face.third);
        }
        return true;
    }

    private static float SquaredDistanceXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    private static double Cross(Vector3 a, Vector3 b, Vector3 c)
        => ((double)b.x - a.x) * ((double)c.z - a.z) - ((double)b.z - a.z) * ((double)c.x - a.x);

    private static bool FacesUp(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - a, c - a).y > 0;
}
