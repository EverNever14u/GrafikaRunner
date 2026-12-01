using System;
using UnityEngine;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Buduje siatkę low poly z funkcji wysokości: każdy trójkąt ma własne 3 wierzchołki
    /// i normalną ściany → płaskie cieniowanie bez specjalnego shadera.
    /// </summary>
    public static class TerrainMeshBuilder
    {
        public static MeshData Build(Func<float, float, float> height,
            float xMin, float xMax, float zStart, float zEnd, int segmentsX, int segmentsZ)
        {
            if (height == null) throw new ArgumentNullException(nameof(height));
            if (xMax <= xMin) throw new ArgumentException("xMax must be greater than xMin");
            if (zEnd <= zStart) throw new ArgumentException("zEnd must be greater than zStart");
            if (segmentsX < 1 || segmentsZ < 1) throw new ArgumentException("segment counts must be >= 1");

            // siatka punktów (wysokości liczone raz na węzeł)
            var grid = new Vector3[segmentsX + 1, segmentsZ + 1];
            for (int ix = 0; ix <= segmentsX; ix++)
            {
                float x = Mathf.Lerp(xMin, xMax, ix / (float)segmentsX);
                for (int iz = 0; iz <= segmentsZ; iz++)
                {
                    float z = Mathf.Lerp(zStart, zEnd, iz / (float)segmentsZ);
                    grid[ix, iz] = new Vector3(x, height(x, z), z);
                }
            }

            int count = segmentsX * segmentsZ * 6;
            var data = new MeshData
            {
                vertices = new Vector3[count],
                normals = new Vector3[count],
                triangles = new int[count]
            };

            int v = 0;
            for (int ix = 0; ix < segmentsX; ix++)
            for (int iz = 0; iz < segmentsZ; iz++)
            {
                Vector3 p00 = grid[ix, iz], p10 = grid[ix + 1, iz];
                Vector3 p01 = grid[ix, iz + 1], p11 = grid[ix + 1, iz + 1];

                // naprzemienna przekątna — typowy wygląd low poly; kolejność zgodna z ruchem wskazówek zegara patrząc z góry
                if (((ix + iz) & 1) == 0)
                {
                    AddTriangle(data, ref v, p00, p01, p11);
                    AddTriangle(data, ref v, p00, p11, p10);
                }
                else
                {
                    AddTriangle(data, ref v, p00, p01, p10);
                    AddTriangle(data, ref v, p01, p11, p10);
                }
            }

            return data;
        }

        static void AddTriangle(MeshData data, ref int v, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            data.vertices[v] = a; data.vertices[v + 1] = b; data.vertices[v + 2] = c;
            data.normals[v] = data.normals[v + 1] = data.normals[v + 2] = normal;
            data.triangles[v] = v; data.triangles[v + 1] = v + 1; data.triangles[v + 2] = v + 2;
            v += 3;
        }
    }
}
