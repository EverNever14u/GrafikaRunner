using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class EnemyMeshBuilderTests
    {
        static void AssertFlatShadedAndConsistent(MeshData[] parts)
        {
            foreach (var m in parts)
            {
                Assert.Greater(m.triangles.Length, 0);
                Assert.AreEqual(m.vertices.Length, m.triangles.Length);
                for (int t = 0; t < m.triangles.Length; t += 3)
                {
                    Vector3 a = m.vertices[t], b = m.vertices[t + 1], c = m.vertices[t + 2];
                    Vector3 face = Vector3.Cross(b - a, c - a).normalized;
                    Assert.Less(Vector3.Distance(face, m.normals[t]), 1e-3f, "normal matches winding");
                }
            }
        }

        [Test]
        public void Drone_HasBodyRotorsAndLight_FitsItsRadius()
        {
            var parts = EnemyMeshBuilder.Drone(radius: 1f);
            AssertFlatShadedAndConsistent(parts);
            Assert.AreEqual(3, parts.Length);

            var v = parts.SelectMany(p => p.vertices).ToArray();
            Assert.LessOrEqual(v.Max(p => Mathf.Sqrt(p.x * p.x + p.z * p.z)), 1.25f, "fits (roughly) the collision radius");
            Assert.LessOrEqual(v.Max(p => Mathf.Abs(p.y)), 1f);
        }

        [Test]
        public void Crawler_HasBodyLegsAndLight_StandsOnGround()
        {
            var parts = EnemyMeshBuilder.Crawler(radius: 1.6f, height: 1.5f);
            AssertFlatShadedAndConsistent(parts);
            Assert.AreEqual(3, parts.Length);

            var v = parts.SelectMany(p => p.vertices).ToArray();
            Assert.AreEqual(0f, v.Min(p => p.y), 1e-3f, "feet on the ground");
            Assert.LessOrEqual(v.Max(p => p.y), 1.5f + 1e-3f, "not taller than its collision height");
            Assert.LessOrEqual(v.Max(p => Mathf.Sqrt(p.x * p.x + p.z * p.z)), 1.6f * 1.15f);
        }

        [Test]
        public void Shadow_IsFlatDisc_FacingUp()
        {
            var disc = EnemyMeshBuilder.ShadowDisc(radius: 1f, segments: 16);

            Assert.AreEqual(16 * 3, disc.triangles.Length);
            foreach (var n in disc.normals) Assert.Greater(n.y, 0.99f);
            foreach (var p in disc.vertices) Assert.AreEqual(0f, p.y, 1e-6f);
        }
    }
}
