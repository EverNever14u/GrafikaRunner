using System;
using ToTheStars.Core.Ship;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.Ship
{
    /// <summary>Zamienia części statku na <see cref="Mesh"/> z jednym submeshem na część (wspólne dla gry i wypiekania modelu).</summary>
    public static class ShipMeshFactory
    {
        public static Mesh CreateMesh(ShipMeshParts parts, string name = "Ship")
        {
            MeshData[] all = parts.All;
            int total = 0;
            foreach (var p in all) total += p.vertices.Length;

            var vertices = new Vector3[total];
            var normals = new Vector3[total];
            int offset = 0;
            foreach (var p in all)
            {
                Array.Copy(p.vertices, 0, vertices, offset, p.vertices.Length);
                Array.Copy(p.normals, 0, normals, offset, p.normals.Length);
                offset += p.vertices.Length;
            }

            var mesh = new Mesh { name = name, subMeshCount = all.Length, vertices = vertices, normals = normals };
            offset = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var triangles = new int[all[i].triangles.Length];
                for (int t = 0; t < triangles.Length; t++) triangles[t] = all[i].triangles[t] + offset;
                mesh.SetTriangles(triangles, i);
                offset += all[i].vertices.Length;
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
