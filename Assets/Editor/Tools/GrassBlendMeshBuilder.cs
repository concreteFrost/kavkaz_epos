using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Готовит нормали маски покрытия, сохраняя исходную геометрию и нормали освещения.</summary>
internal static class GrassBlendMeshBuilder
{
    internal const int CoverageUvChannel = 3;
    internal const float CoverageNormalTag = -3f;
    private const float FingerprintFormat = -2f;

    internal static bool HasCoverageNormals(Mesh mesh)
    {
        if (mesh.vertexCount == 0 || !mesh.HasVertexAttribute(VertexAttribute.TexCoord3)
            || mesh.GetVertexAttributeFormat(VertexAttribute.TexCoord3) != VertexAttributeFormat.Float32
            || mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord3) != 4) return false;
        using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(mesh))
        {
            int stream = mesh.GetVertexAttributeStream(VertexAttribute.TexCoord3);
            int offset = mesh.GetVertexAttributeOffset(VertexAttribute.TexCoord3) / sizeof(float);
            return snapshot[0].GetVertexData<float>(stream)[offset + 3] == CoverageNormalTag;
        }
    }

    internal static string Fingerprint(Mesh mesh)
    {
        using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(mesh))
        using (var hash = SHA256.Create())
        using (var metadata = new MemoryStream())
        using (var writer = new BinaryWriter(metadata))
        {
            var data = snapshot[0];
            writer.Write(FingerprintFormat);
            writer.Write(mesh.vertexCount);
            writer.Write((int)data.indexFormat);
            var attributes = mesh.GetVertexAttributes();
            writer.Write(attributes.Length);
            foreach (var attr in attributes)
            {
                writer.Write((int)attr.attribute); writer.Write((int)attr.format);
                writer.Write(attr.dimension); writer.Write(attr.stream);
            }
            writer.Write(mesh.bounds.center.x); writer.Write(mesh.bounds.center.y); writer.Write(mesh.bounds.center.z);
            writer.Write(mesh.bounds.size.x); writer.Write(mesh.bounds.size.y); writer.Write(mesh.bounds.size.z);
            for (int i = 0; i < data.subMeshCount; i++)
            {
                var submesh = data.GetSubMesh(i);
                writer.Write(submesh.indexStart); writer.Write(submesh.indexCount);
                writer.Write(submesh.baseVertex); writer.Write((int)submesh.topology);
                writer.Write(submesh.firstVertex); writer.Write(submesh.vertexCount);
                writer.Write(submesh.bounds.center.x); writer.Write(submesh.bounds.center.y); writer.Write(submesh.bounds.center.z);
                writer.Write(submesh.bounds.size.x); writer.Write(submesh.bounds.size.y); writer.Write(submesh.bounds.size.z);
            }
            writer.Flush();
            byte[] bytes = metadata.ToArray();
            hash.TransformBlock(bytes, 0, bytes.Length, bytes, 0);
            for (int stream = 0; stream < data.vertexBufferCount; stream++)
            {
                bytes = data.GetVertexData<byte>(stream).ToArray();
                hash.TransformBlock(bytes, 0, bytes.Length, bytes, 0);
            }
            bytes = data.GetIndexData<byte>().ToArray();
            hash.TransformFinalBlock(bytes, 0, bytes.Length);
            return BitConverter.ToString(hash.Hash).Replace("-", "").ToLowerInvariant();
        }
    }

    internal static Mesh Build(Mesh source)
    {
        if (source.blendShapeCount != 0)
            throw new InvalidOperationException("Подготовка покрытия рассчитана на статические меши без Blend Shapes.");
        using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(source))
        {
            var input = snapshot[0];
            if (!input.HasVertexAttribute(VertexAttribute.Normal) || !input.HasVertexAttribute(VertexAttribute.Tangent))
                throw new InvalidOperationException("Мешу нужны нормали и касательные для подготовки покрытия: " + source.name);
            Mesh result = CopyMesh(source, input);
            using (var vertices = new NativeArray<Vector3>(input.vertexCount, Allocator.Temp))
            using (var normals = new NativeArray<Vector3>(input.vertexCount, Allocator.Temp))
            using (var tangents = new NativeArray<Vector4>(input.vertexCount, Allocator.Temp))
            {
                input.GetVertices(vertices);
                input.GetTangents(tangents);
                bool hasNormals = input.HasVertexAttribute(VertexAttribute.Normal);
                if (hasNormals) input.GetNormals(normals);
                var sums = new Dictionary<Vector3, Vector3>(input.vertexCount);
                var indices16 = input.indexFormat == IndexFormat.UInt16 ? input.GetIndexData<ushort>() : default;
                var indices32 = input.indexFormat == IndexFormat.UInt32 ? input.GetIndexData<uint>() : default;
                for (int submeshIndex = 0; submeshIndex < input.subMeshCount; submeshIndex++)
                {
                    var submesh = input.GetSubMesh(submeshIndex);
                    if (submesh.topology != MeshTopology.Triangles) continue;
                    for (int index = submesh.indexStart; index < submesh.indexStart + submesh.indexCount; index += 3)
                    {
                        int a = (input.indexFormat == IndexFormat.UInt16 ? indices16[index] : (int)indices32[index]) + submesh.baseVertex;
                        int b = (input.indexFormat == IndexFormat.UInt16 ? indices16[index + 1] : (int)indices32[index + 1]) + submesh.baseVertex;
                        int c = (input.indexFormat == IndexFormat.UInt16 ? indices16[index + 2] : (int)indices32[index + 2]) + submesh.baseVertex;
                        Vector3 ab = vertices[b] - vertices[a], ac = vertices[c] - vertices[a], bc = vertices[c] - vertices[b];
                        Vector3 cross = Vector3.Cross(ab, ac);
                        float area = cross.magnitude;
                        if (area <= 0f) continue;
                        Vector3 face = cross / area;
                        if (hasNormals && Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f) face = -face;
                        Add(sums, vertices[a], face * Mathf.Atan2(area, Vector3.Dot(ab, ac)));
                        Add(sums, vertices[b], face * Mathf.Atan2(area, Vector3.Dot(-ab, bc)));
                        Add(sums, vertices[c], face * Mathf.Atan2(area, Vector3.Dot(-ac, -bc)));
                    }
                }
                var uv = new List<Vector4>(input.vertexCount);
                for (int i = 0; i < input.vertexCount; i++)
                {
                    sums.TryGetValue(vertices[i], out Vector3 normal);
                    if (normal.sqrMagnitude == 0f && hasNormals) normal = normals[i];
                    normal.Normalize();
                    Vector3 basisNormal = normals[i].normalized;
                    Vector3 tangent = new Vector3(tangents[i].x, tangents[i].y, tangents[i].z);
                    tangent = (tangent - basisNormal * Vector3.Dot(tangent, basisNormal)).normalized;
                    Vector3 bitangent = Vector3.Cross(basisNormal, tangent) * Mathf.Sign(tangents[i].w);
                    uv.Add(normal.sqrMagnitude > 0f && tangent.sqrMagnitude > 0f
                        ? new Vector4(Vector3.Dot(normal, tangent), Vector3.Dot(normal, bitangent),
                            Vector3.Dot(normal, basisNormal), CoverageNormalTag) : Vector4.zero);
                }
                result.SetUVs(CoverageUvChannel, uv);
            }
            result.bounds = source.bounds;
            result.name = source.name + " Grass Blend";
            return result;
        }
    }

    private static void Add(Dictionary<Vector3, Vector3> sums, Vector3 position, Vector3 normal)
    {
        sums.TryGetValue(position, out Vector3 sum);
        sums[position] = sum + normal;
    }

    private static Mesh CopyMesh(Mesh source, Mesh.MeshData input)
    {
        var output = Mesh.AllocateWritableMeshData(1);
        try
        {
            var data = output[0];
            data.SetVertexBufferParams(input.vertexCount, source.GetVertexAttributes());
            for (int stream = 0; stream < input.vertexBufferCount; stream++)
                input.GetVertexData<byte>(stream).CopyTo(data.GetVertexData<byte>(stream));
            int indexSize = input.indexFormat == IndexFormat.UInt16 ? sizeof(ushort) : sizeof(uint);
            data.SetIndexBufferParams(input.GetIndexData<byte>().Length / indexSize, input.indexFormat);
            input.GetIndexData<byte>().CopyTo(data.GetIndexData<byte>());
            data.subMeshCount = input.subMeshCount;
            for (int i = 0; i < input.subMeshCount; i++)
                data.SetSubMesh(i, input.GetSubMesh(i), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            var result = new Mesh();
            Mesh.ApplyAndDisposeWritableMeshData(output, result, MeshUpdateFlags.DontRecalculateBounds);
            return result;
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }
}
