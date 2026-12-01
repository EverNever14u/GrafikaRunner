using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class TerrainMeshBuilderTests
    {
        static float Wavy(float x, float z) => Mathf.Sin(x * 0.3f) * 2f + Mathf.Cos(z * 0.2f) * 3f;

        static MeshData Build(int segX = 4, int segZ = 5) =>
            TerrainMeshBuilder.Build(Wavy, -10f, 10f, 0f, 50f, segX, segZ);

        [Test]
        public void Build_TriangleCount_IsTwoPerCell()
        {
            var m = Build(4, 5);

            Assert.AreEqual(4 * 5 * 2 * 3, m.triangles.Length);
        }

        [Test]
        public void Build_FlatShading_NoSharedVertices()
        {
            var m = Build();

            Assert.AreEqual(m.triangles.Length, m.vertices.Length);
            for (int i = 0; i < m.triangles.Length; i++)
                Assert.AreEqual(i, m.triangles[i]);
        }

        [Test]
        public void Build_VerticesLieOnSurface()
        {
            var m = Build();

            foreach (var v in m.vertices)
                Assert.AreEqual(Wavy(v.x, v.z), v.y, 1e-4f, $"v={v}");
        }

        [Test]
        public void Build_CoversRequestedBounds()
        {
            var m = Build();
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var v in m.vertices)
            {
                minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x);
                minZ = Mathf.Min(minZ, v.z); maxZ = Mathf.Max(maxZ, v.z);
            }

            Assert.AreEqual(-10f, minX, 1e-5f);
            Assert.AreEqual(10f, maxX, 1e-5f);
            Assert.AreEqual(0f, minZ, 1e-5f);
            Assert.AreEqual(50f, maxZ, 1e-5f);
        }

        [Test]
        public void Build_NormalsAreUnitFaceNormalsPointingUp()
        {
            var m = Build();

            Assert.AreEqual(m.vertices.Length, m.normals.Length);
            for (int t = 0; t < m.triangles.Length; t += 3)
            {
                Vector3 a = m.vertices[t], b = m.vertices[t + 1], c = m.vertices[t + 2];
                Vector3 face = Vector3.Cross(b - a, c - a).normalized;

                Assert.Greater(face.y, 0f, "triangle winding must face up (clockwise from above)");
                for (int k = 0; k < 3; k++)
                {
                    Assert.AreEqual(1f, m.normals[t + k].magnitude, 1e-4f);
                    Assert.Less(Vector3.Distance(face, m.normals[t + k]), 1e-4f);
                }
            }
        }

        [Test]
        public void Build_AdjacentChunks_ShareEdgeHeights()
        {
            var first = TerrainMeshBuilder.Build(Wavy, -10f, 10f, 0f, 50f, 4, 5);
            var second = TerrainMeshBuilder.Build(Wavy, -10f, 10f, 50f, 100f, 4, 5);

            foreach (var v in first.vertices)
            {
                if (Mathf.Abs(v.z - 50f) > 1e-4f) continue;
                bool found = Array.Exists(second.vertices, w =>
                    Mathf.Abs(w.z - 50f) < 1e-4f && Mathf.Abs(w.x - v.x) < 1e-4f && Mathf.Abs(w.y - v.y) < 1e-4f);
                Assert.IsTrue(found, $"edge vertex {v} missing in next chunk");
            }
        }

        [Test]
        public void Build_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => TerrainMeshBuilder.Build(null, -1f, 1f, 0f, 1f, 1, 1));
            Assert.Throws<ArgumentException>(() => TerrainMeshBuilder.Build(Wavy, 1f, -1f, 0f, 1f, 1, 1));
            Assert.Throws<ArgumentException>(() => TerrainMeshBuilder.Build(Wavy, -1f, 1f, 5f, 5f, 1, 1));
            Assert.Throws<ArgumentException>(() => TerrainMeshBuilder.Build(Wavy, -1f, 1f, 0f, 1f, 0, 1));
        }
    }
}
