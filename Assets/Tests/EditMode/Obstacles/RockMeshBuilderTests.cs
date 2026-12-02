using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class RockMeshBuilderTests
    {
        [Test]
        public void Rock_IsFlatShaded_WithNormalsMatchingWinding_AndPointingOutward()
        {
            MeshData m = RockMeshBuilder.Build(seed: 1);
            var center = new Vector3(0f, 0.4f, 0f);

            Assert.AreEqual(m.vertices.Length, m.triangles.Length);
            for (int t = 0; t < m.triangles.Length; t += 3)
            {
                Vector3 a = m.vertices[t], b = m.vertices[t + 1], c = m.vertices[t + 2];
                Vector3 face = Vector3.Cross(b - a, c - a).normalized;
                Vector3 centroid = (a + b + c) / 3f;
                Assert.Less(Vector3.Distance(face, m.normals[t]), 1e-3f, "normal matches winding");
                Assert.Greater(Vector3.Dot(face, centroid - center), 0f, "face points outward");
            }
        }

        [Test]
        public void Rock_FitsUnitVolume_AndSitsOnGround()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var v = RockMeshBuilder.Build(seed).vertices;

                // model sięga dokładnie od −1 do +1 w osi x i z (po obu stronach!) — skala modelu odpowiada półosiom
                // elipsy zderzenia, więc model nigdzie wzdłuż osi nie jest węższy niż strefa zderzenia
                Assert.AreEqual(1f, v.Max(p => p.x), 1e-4f, $"seed={seed} +x");
                Assert.AreEqual(-1f, v.Min(p => p.x), 1e-4f, $"seed={seed} -x");
                Assert.AreEqual(1f, v.Max(p => p.z), 1e-4f, $"seed={seed} +z");
                Assert.AreEqual(-1f, v.Min(p => p.z), 1e-4f, $"seed={seed} -z");
            }

            var v2 = RockMeshBuilder.Build(seed: 2).vertices;
            Assert.AreEqual(1f, v2.Max(p => p.y), 1e-4f, "height = 1");
            Assert.AreEqual(0f, v2.Min(p => p.y), 1e-4f, "flat bottom at y = 0");
        }

        [Test]
        public void Seeds_GiveDifferentButDeterministicShapes()
        {
            var a = RockMeshBuilder.Build(5).vertices;
            var b = RockMeshBuilder.Build(5).vertices;
            var c = RockMeshBuilder.Build(6).vertices;

            CollectionAssert.AreEqual(a, b);
            Assert.IsTrue(a.Zip(c, (p, q) => Vector3.Distance(p, q) > 1e-3f).Any(d => d));
        }

        [Test]
        public void Rock_IsLowPoly()
        {
            Assert.That(RockMeshBuilder.Build(1).triangles.Length / 3, Is.InRange(24, 200));
        }
    }
}
