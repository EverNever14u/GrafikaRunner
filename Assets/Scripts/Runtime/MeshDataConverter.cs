using System;
using ToTheStars.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime
{
    /// <summary><see cref="MeshData"/> (czysta logika) → <see cref="Mesh"/> (Unity).</summary>
    public static class MeshDataConverter
    {
        /// <summary>Jedna część → jeden submesh.</summary>
        public static Mesh ToMesh(MeshData data, string name) => ToMesh(new[] { data }, name);

        /// <summary>Kilka części → jeden submesh na część (każda może mieć inny materiał).</summary>
        public static Mesh ToMesh(MeshData[] parts, string name)
        {
            int total = 0;
            foreach (var p in parts) total += p.vertices.Length;

            var vertices = new Vector3[total];
            var normals = new Vector3[total];
            int offset = 0;
            foreach (var p in parts)
            {
                Array.Copy(p.vertices, 0, vertices, offset, p.vertices.Length);
                Array.Copy(p.normals, 0, normals, offset, p.normals.Length);
                offset += p.vertices.Length;
            }

            var mesh = new Mesh { name = name };
            if (total > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.subMeshCount = parts.Length;
            offset = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                var triangles = new int[parts[i].triangles.Length];
                for (int t = 0; t < triangles.Length; t++) triangles[t] = parts[i].triangles[t] + offset;
                mesh.SetTriangles(triangles, i);
                offset += parts[i].vertices.Length;
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
