using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Убирает петли берегов и триангулирует внешний контур широкого русла в редакторе.
/// </summary>
internal static class RiverSurfaceTriangulator
{
    private const double PositionTolerance = 0.0001;
    private const double AreaTolerance = PositionTolerance * PositionTolerance;

    private struct Vertex
    {
        public Vector3 Position;
        public Vector3 Normal;
        public Vector4 Tangent;
        public Vector2 UV;

        public static Vertex Lerp(Vertex a, Vertex b, float t)
        {
            Vector3 normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized;
            Vector3 tangent = Vector3.ProjectOnPlane(Vector3.Lerp((Vector3)a.Tangent, (Vector3)b.Tangent, t), normal);
            // В месте встречи противоположных потоков сохраняем одно направление вместо нулевого вектора.
            if (tangent.sqrMagnitude <= AreaTolerance)
                tangent = Vector3.ProjectOnPlane((Vector3)(t < 0.5f ? a.Tangent : b.Tangent), normal);
            tangent.Normalize();
            return new Vertex
            {
                Position = Vector3.Lerp(a.Position, b.Position, t),
                Normal = normal,
                Tangent = new Vector4(tangent.x, tangent.y, tangent.z, -1f),
                UV = Vector2.Lerp(a.UV, b.UV, t)
            };
        }
    }

    private sealed class Edge
    {
        public int Start;
        public int End;
        public readonly List<(double t, int node)> Splits = new();
        public float MinX;
        public float MaxX;
        public float MinZ;
        public float MaxZ;
    }

    public static Mesh Build(Vector3[] positions, Vector3[] normals, Vector4[] tangents, Vector2[] uv)
    {
        var vertices = new List<Vertex>();
        var lookup = new Dictionary<(long, long), int>();
        var outline = new List<int>(positions.Length);
        var originalNodes = new int[positions.Length];
        for (int i = 0; i < positions.Length; i += 2) AddOriginal(i);
        for (int i = positions.Length - 1; i > 0; i -= 2) AddOriginal(i);

        void AddOriginal(int index)
        {
            int node = AddVertex(new Vertex
            {
                Position = positions[index], Normal = normals[index], Tangent = tangents[index], UV = uv[index]
            }, vertices, lookup);
            originalNodes[index] = node;
            outline.Add(node);
        }

        var edges = new List<Edge>(outline.Count);
        for (int i = 0; i < outline.Count; i++)
        {
            AddEdge(outline[i], outline[(i + 1) % outline.Count]);
        }
        // Поперечные рёбра и диагонали сохраняют всю исходную ширину даже при вывернутом внутреннем береге.
        for (int i = 2; i < originalNodes.Length - 2; i += 2)
            AddEdge(originalNodes[i], originalNodes[i + 1]);
        for (int i = 0; i < originalNodes.Length - 2; i += 2)
            AddEdge(originalNodes[i + 1], originalNodes[i + 2]);

        void AddEdge(int start, int end)
        {
            if (start == end) return;
            Vector3 a = vertices[start].Position;
            Vector3 b = vertices[end].Position;
            var edge = new Edge
            {
                Start = start, End = end,
                MinX = Mathf.Min(a.x, b.x), MaxX = Mathf.Max(a.x, b.x),
                MinZ = Mathf.Min(a.z, b.z), MaxZ = Mathf.Max(a.z, b.z)
            };
            edge.Splits.Add((0, start));
            edge.Splits.Add((1, end));
            edges.Add(edge);
        }

        return BuildGraphMesh(vertices, lookup, edges, positions.Length, (positions.Length - 2) * 3);
    }

    public static Mesh Combine(IReadOnlyList<Mesh> surfaces, int vertexBudget, int indexBudget)
    {
        var vertices = new List<Vertex>();
        var lookup = new Dictionary<(long, long), int>();
        var edges = new List<Edge>();
        var uniqueEdges = new HashSet<(int, int)>();
        foreach (Mesh surface in surfaces)
        {
            Vector3[] positions = surface.vertices;
            Vector3[] normals = surface.normals;
            Vector4[] tangents = surface.tangents;
            Vector2[] uv = surface.uv;
            int[] indices = surface.triangles;
            var nodes = new int[positions.Length];
            for (int i = 0; i < nodes.Length; i++)
                nodes[i] = AddVertex(new Vertex
                {
                    Position = positions[i], Normal = normals[i], Tangent = tangents[i], UV = uv[i]
                }, vertices, lookup);
            for (int i = 0; i < indices.Length; i += 3)
            {
                AddEdge(nodes[indices[i]], nodes[indices[i + 1]]);
                AddEdge(nodes[indices[i + 1]], nodes[indices[i + 2]]);
                AddEdge(nodes[indices[i + 2]], nodes[indices[i]]);
            }
        }
        void AddEdge(int a, int b)
        {
            if (a == b || !uniqueEdges.Add((Math.Min(a, b), Math.Max(a, b)))) return;
            Vector3 start = vertices[a].Position;
            Vector3 end = vertices[b].Position;
            var edge = new Edge
            {
                Start = a, End = b,
                MinX = Mathf.Min(start.x, end.x), MaxX = Mathf.Max(start.x, end.x),
                MinZ = Mathf.Min(start.z, end.z), MaxZ = Mathf.Max(start.z, end.z)
            };
            edge.Splits.Add((0, a));
            edge.Splits.Add((1, b));
            edges.Add(edge);
        }
        return BuildGraphMesh(vertices, lookup, edges, vertexBudget, indexBudget, false);
    }

    private static Mesh BuildGraphMesh(List<Vertex> vertices, Dictionary<(long, long), int> lookup,
        List<Edge> edges, int vertexBudget, int indexBudget, bool preserveBoundaryAttributes = true)
    {
        edges.Sort((a, b) => a.MinX.CompareTo(b.MinX));
        for (int i = 0; i < edges.Count; i++)
        {
            Edge a = edges[i];
            for (int j = i + 1; j < edges.Count; j++)
            {
                Edge b = edges[j];
                if (b.MinX > a.MaxX + PositionTolerance) break;
                if (b.MinZ > a.MaxZ + PositionTolerance || a.MinZ > b.MaxZ + PositionTolerance) continue;
                SplitIntersection(a, b, vertices, lookup);
            }
        }

        var neighbours = new List<int>[vertices.Count];
        for (int i = 0; i < neighbours.Length; i++) neighbours[i] = new List<int>();
        foreach (Edge edge in edges)
        {
            edge.Splits.Sort((a, b) => a.t.CompareTo(b.t));
            for (int i = 1; i < edge.Splits.Count; i++)
            {
                int a = edge.Splits[i - 1].node;
                int b = edge.Splits[i].node;
                if (a == b) continue;
                if (!neighbours[a].Contains(b)) neighbours[a].Add(b);
                if (!neighbours[b].Contains(a)) neighbours[b].Add(a);
            }
        }
        for (int i = 0; i < neighbours.Length; i++)
        {
            Vector3 center = vertices[i].Position;
            neighbours[i].Sort((a, b) => Math.Atan2(vertices[a].Position.z - center.z, vertices[a].Position.x - center.x)
                .CompareTo(Math.Atan2(vertices[b].Position.z - center.z, vertices[b].Position.x - center.x)));
        }

        List<int> boundary = TraceOutside(vertices, neighbours);
        var triangles = new List<int>();
        TriangulateBoundary(boundary, vertices, triangles, preserveBoundaryAttributes);
        if (triangles.Count == 0)
            throw new ArgumentException("У русла не осталось поверхности. Проверьте положение узлов кривой.");

        // Сохраняем заданный пользователем бюджет геометрии; внутренние пересечения в mesh не попадают.
        var used = new Dictionary<int, int>();
        foreach (int index in triangles)
            if (!used.ContainsKey(index)) used.Add(index, used.Count);
        if (used.Count > vertexBudget || triangles.Count > indexBudget)
            throw new ArgumentException("Для сложного контура не хватает заданного числа сегментов. Увеличьте число сегментов.");
        var resultPositions = new Vector3[used.Count];
        var resultNormals = new Vector3[used.Count];
        var resultTangents = new Vector4[used.Count];
        var resultUV = new Vector2[used.Count];
        foreach (var pair in used)
        {
            Vertex vertex = vertices[pair.Key];
            resultPositions[pair.Value] = vertex.Position;
            resultNormals[pair.Value] = vertex.Normal;
            Vector3 tangent = Vector3.ProjectOnPlane((Vector3)vertex.Tangent, vertex.Normal).normalized;
            resultTangents[pair.Value] = new Vector4(tangent.x, tangent.y, tangent.z, -1f);
            resultUV[pair.Value] = vertex.UV;
        }
        for (int i = 0; i < triangles.Count; i++) triangles[i] = used[triangles[i]];
        var mesh = new Mesh { name = "River Surface", indexFormat = used.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.vertices = resultPositions;
        mesh.normals = resultNormals;
        mesh.tangents = resultTangents;
        mesh.uv = resultUV;
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static int AddVertex(Vertex vertex, List<Vertex> vertices, Dictionary<(long, long), int> lookup)
    {
        var key = ((long)Math.Round(vertex.Position.x / PositionTolerance),
            (long)Math.Round(vertex.Position.z / PositionTolerance));
        if (lookup.TryGetValue(key, out int index)) return index;
        index = vertices.Count;
        vertices.Add(vertex);
        lookup.Add(key, index);
        return index;
    }

    private static void SplitIntersection(Edge a, Edge b, List<Vertex> vertices, Dictionary<(long, long), int> lookup)
    {
        Vertex a0 = vertices[a.Start];
        Vertex a1 = vertices[a.End];
        Vertex b0 = vertices[b.Start];
        Vertex b1 = vertices[b.End];
        double ax = (double)a1.Position.x - a0.Position.x;
        double az = (double)a1.Position.z - a0.Position.z;
        double bx = (double)b1.Position.x - b0.Position.x;
        double bz = (double)b1.Position.z - b0.Position.z;
        double dx = (double)b0.Position.x - a0.Position.x;
        double dz = (double)b0.Position.z - a0.Position.z;
        double denominator = ax * bz - az * bx;
        if (Math.Abs(denominator) <= AreaTolerance)
        {
            if (Math.Abs(dx * az - dz * ax) > AreaTolerance) return;
            AddCollinearSplit(a, b.Start, vertices);
            AddCollinearSplit(a, b.End, vertices);
            AddCollinearSplit(b, a.Start, vertices);
            AddCollinearSplit(b, a.End, vertices);
            return;
        }
        double ta = (dx * bz - dz * bx) / denominator;
        double tb = (dx * az - dz * ax) / denominator;
        if (ta < 0 || ta > 1 || tb < 0 || tb > 1) return;
        Vertex intersection = Vertex.Lerp(Vertex.Lerp(a0, a1, (float)ta), Vertex.Lerp(b0, b1, (float)tb), 0.5f);
        int node = AddVertex(intersection, vertices, lookup);
        a.Splits.Add((ta, node));
        b.Splits.Add((tb, node));
    }

    private static void AddCollinearSplit(Edge edge, int node, List<Vertex> vertices)
    {
        Vector3 a = vertices[edge.Start].Position;
        Vector3 b = vertices[edge.End].Position;
        Vector3 p = vertices[node].Position;
        double dx = (double)b.x - a.x;
        double dz = (double)b.z - a.z;
        double lengthSquared = dx * dx + dz * dz;
        if (lengthSquared <= AreaTolerance) return;
        double t = (((double)p.x - a.x) * dx + ((double)p.z - a.z) * dz) / lengthSquared;
        if (t > 0 && t < 1) edge.Splits.Add((t, node));
    }

    private static List<int> TraceOutside(List<Vertex> vertices, List<int>[] neighbours)
    {
        int start = 0;
        int directedEdges = 0;
        for (int i = 0; i < neighbours.Length; i++)
        {
            directedEdges += neighbours[i].Count;
            Vector3 candidate = vertices[i].Position;
            Vector3 current = vertices[start].Position;
            if (candidate.x < current.x || (candidate.x == current.x && candidate.z < current.z)) start = i;
        }
        if (neighbours[start].Count < 2)
            throw new ArgumentException("Не удалось замкнуть берега русла. Проверьте совпадающие узлы.");
        var boundary = new List<int>();
        int previous = start;
        int next = neighbours[start][neighbours[start].Count - 1];
        int first = next;
        for (int step = 0; step <= directedEdges; step++)
        {
            boundary.Add(previous);
            List<int> adjacent = neighbours[next];
            int back = adjacent.IndexOf(previous);
            int outgoing = adjacent[(back + adjacent.Count - 1) % adjacent.Count];
            previous = next;
            next = outgoing;
            if (previous == start && next == first) return boundary;
        }
        throw new ArgumentException("Не удалось обойти внешний контур русла.");
    }

    private static void TriangulateBoundary(List<int> polygon, List<Vertex> vertices, List<int> triangles, bool preserveBoundaryAttributes)
    {
        // Касающиеся петли образуют несколько участков с общей вершиной.
        var seen = new Dictionary<int, int>();
        for (int i = 0; i < polygon.Count; i++)
        {
            if (!seen.TryGetValue(polygon[i], out int first)) { seen.Add(polygon[i], i); continue; }
            var loop = polygon.GetRange(first, i - first);
            polygon.RemoveRange(first, i - first);
            TriangulateBoundary(loop, vertices, triangles, preserveBoundaryAttributes);
            TriangulateBoundary(polygon, vertices, triangles, preserveBoundaryAttributes);
            return;
        }
        RemoveCollinear(polygon, vertices, preserveBoundaryAttributes);
        if (polygon.Count < 3) return;
        double area = 0;
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector3 a = vertices[polygon[i]].Position;
            Vector3 b = vertices[polygon[(i + 1) % polygon.Count]].Position;
            area += (double)a.x * b.z - (double)b.x * a.z;
        }
        if (Math.Abs(area) <= AreaTolerance) return;
        if (area > 0) { polygon.Reverse(); area = -area; }
        while (polygon.Count > 3)
        {
            int ear = -1;
            double earArea = 0;
            float bestSpan = float.PositiveInfinity;
            float bestDiagonal = float.PositiveInfinity;
            for (int i = 0; i < polygon.Count; i++)
            {
                int a = polygon[(i + polygon.Count - 1) % polygon.Count];
                int b = polygon[i];
                int c = polygon[(i + 1) % polygon.Count];
                double candidateArea = Cross(vertices[a].Position, vertices[b].Position, vertices[c].Position);
                if (candidateArea >= -AreaTolerance || area - candidateArea >= -AreaTolerance) continue;
                if (!preserveBoundaryAttributes
                    && Vector3.Cross(vertices[b].Position - vertices[a].Position, vertices[c].Position - vertices[a].Position).y <= 0) continue;
                // Короткие связи вдоль V сохраняют поперечные сечения высоты и направление потока.
                float span = Mathf.Max(vertices[a].UV.y, Mathf.Max(vertices[b].UV.y, vertices[c].UV.y))
                    - Mathf.Min(vertices[a].UV.y, Mathf.Min(vertices[b].UV.y, vertices[c].UV.y));
                float diagonal = (vertices[a].Position - vertices[c].Position).sqrMagnitude;
                if (span > bestSpan || (span == bestSpan && diagonal >= bestDiagonal)) continue;
                bool occupied = false;
                foreach (int point in polygon)
                {
                    if (point == a || point == b || point == c) continue;
                    Vector3 p = vertices[point].Position;
                    if (Cross(vertices[a].Position, vertices[b].Position, p) > AreaTolerance
                        || Cross(vertices[b].Position, vertices[c].Position, p) > AreaTolerance
                        || Cross(vertices[c].Position, vertices[a].Position, p) > AreaTolerance) continue;
                    occupied = true;
                    break;
                }
                if (occupied) continue;
                ear = i;
                earArea = candidateArea;
                bestSpan = span;
                bestDiagonal = diagonal;
            }
            if (ear < 0) throw new ArgumentException("Не удалось разбить контур русла на треугольники. Проверьте узлы кривой.");
            triangles.Add(polygon[(ear + polygon.Count - 1) % polygon.Count]);
            triangles.Add(polygon[ear]);
            triangles.Add(polygon[(ear + 1) % polygon.Count]);
            polygon.RemoveAt(ear);
            area -= earArea;
        }
        triangles.AddRange(polygon);
    }

    private static void RemoveCollinear(List<int> polygon, List<Vertex> vertices, bool preserveBoundaryAttributes)
    {
        for (int i = polygon.Count - 1; i >= 0 && polygon.Count >= 3; i--)
        {
            Vertex a = vertices[polygon[(i + polygon.Count - 1) % polygon.Count]];
            Vertex b = vertices[polygon[i]];
            Vertex c = vertices[polygon[(i + 1) % polygon.Count]];
            if (!preserveBoundaryAttributes)
            {
                // Направления развилки будут подготовлены заново; почти прямые участки берега не должны давать микротреугольники.
                Vector3 segment = c.Position - a.Position;
                if (segment.sqrMagnitude <= AreaTolerance) { polygon.RemoveAt(i); continue; }
                float fraction = Vector3.Dot(b.Position - a.Position, segment) / segment.sqrMagnitude;
                if (fraction >= 0 && fraction <= 1
                    && (b.Position - Vector3.Lerp(a.Position, c.Position, fraction)).sqrMagnitude <= AreaTolerance) polygon.RemoveAt(i);
                continue;
            }
            if (Math.Abs(Cross(a.Position, b.Position, c.Position)) > AreaTolerance) continue;
            Vector3 delta = c.Position - a.Position;
            if (delta.sqrMagnitude <= AreaTolerance) { polygon.RemoveAt(i); continue; }
            float t = Vector3.Dot(b.Position - a.Position, delta) / delta.sqrMagnitude;
            Vertex expected = Vertex.Lerp(a, c, t);
            if ((expected.Position - b.Position).sqrMagnitude <= AreaTolerance
                && (expected.UV - b.UV).sqrMagnitude <= AreaTolerance
                && (expected.Normal - b.Normal).sqrMagnitude <= AreaTolerance
                && (expected.Tangent - b.Tangent).sqrMagnitude <= AreaTolerance) polygon.RemoveAt(i);
        }
    }

    private static double Cross(Vector3 a, Vector3 b, Vector3 c)
    {
        return ((double)b.x - a.x) * ((double)c.z - a.z) - ((double)b.z - a.z) * ((double)c.x - a.x);
    }
}
