using ToTheStars.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime
{
    /// <summary><see cref="MeshData"/> (czysta logika) → <see cref="Mesh"/> (Unity), jeden submesh.</summary>
    public static class MeshDataConverter
    {
        public static Mesh ToMesh(MeshData data, string name)
        {
            var mesh = new Mesh { name = name };
            if (data.vertices.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.vertices);
            mesh.SetNormals(data.normals);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
