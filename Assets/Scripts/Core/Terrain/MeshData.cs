using UnityEngine;

namespace ToTheStars.Core.Terrain
{
    /// <summary>Surowe dane siatki — niezależne od UnityEngine.Mesh, więc testowalne w EditMode.</summary>
    public class MeshData
    {
        public Vector3[] vertices;
        public Vector3[] normals;
        public int[] triangles;
    }
}
