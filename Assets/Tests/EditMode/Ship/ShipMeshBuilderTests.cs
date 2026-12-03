using System;
using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Ship;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Ship
{
    public class ShipMeshBuilderTests
    {
        static ShipMeshParts Build() => ShipMeshBuilder.Build();

        static Vector3[] AllVertices(ShipMeshParts p) => p.All.SelectMany(m => m.vertices).ToArray();

        [Test]
        public void Build_ProducesAllParts()
        {
            var p = Build();

            Assert.AreEqual(4, p.All.Length);
            foreach (var part in p.All) Assert.Greater(part.triangles.Length, 0);
            Assert.AreEqual(2, p.EngineNozzles.Length);
        }

        [Test]
        public void EveryPart_IsFlatShaded_WithUnitNormalsMatchingWinding()
        {
            foreach (MeshData m in Build().All)
            {
                Assert.AreEqual(m.vertices.Length, m.triangles.Length);
                Assert.AreEqual(m.vertices.Length, m.normals.Length);
                for (int t = 0; t < m.triangles.Length; t += 3)
                {
                    Vector3 a = m.vertices[t], b = m.vertices[t + 1], c = m.vertices[t + 2];
                    Vector3 face = Vector3.Cross(b - a, c - a).normalized;
                    for (int k = 0; k < 3; k++)
                    {
                        Assert.AreEqual(t + k, m.triangles[t + k]);
                        Assert.AreEqual(1f, m.normals[t + k].magnitude, 1e-4f);
                        Assert.Less(Vector3.Distance(face, m.normals[t + k]), 1e-3f, "normal must match winding");
                    }
                }
            }
        }

        [Test]
        public void Ship_IsSymmetricAcrossX()
        {
            foreach (MeshData m in Build().All)
                foreach (var v in m.vertices)
                {
                    var mirror = new Vector3(-v.x, v.y, v.z);
                    Assert.IsTrue(m.vertices.Any(w => Vector3.Distance(w, mirror) < 1e-4f), $"no mirror for {v}");
                }
        }

        [Test]
        public void Ship_HasSlimRacerProportions_AndSitsOnOrigin()
        {
            var parts = Build();
            var v = AllVertices(parts);
            float length = v.Max(p => p.z) - v.Min(p => p.z);
            float width = v.Max(p => p.x) - v.Min(p => p.x);

            var hull = parts.Hull.vertices.Concat(parts.Canopy.vertices).ToArray();
            float hullWidth = hull.Max(p => p.x) - hull.Min(p => p.x);
            float hullHeight = hull.Max(p => p.y) - hull.Min(p => p.y);

            Assert.That(length, Is.InRange(3.8f, 5f), "length");
            Assert.That(width, Is.InRange(2.5f, 3.6f), "wingspan");
            Assert.LessOrEqual(hullWidth, 1.3f, "slim hull");
            Assert.LessOrEqual(hullHeight, 0.9f, "flat hull");
            Assert.GreaterOrEqual(length / hullWidth, 3.2f, "hull is long and narrow");
            Assert.GreaterOrEqual(v.Min(p => p.y), 0f, "bottom at origin");
        }

        [Test]
        public void Fins_AreLowAndSwept_AndSitOnWingTips()
        {
            // Etap 9g: elegantsza, smuklejsza sylwetka — niskie, mocno odchylone do tyłu stateczniki (wcześniej wysokie, ≥ 0.6)
            var p = Build();

            float finHeight = p.FinTip.y - p.FinBaseFront.y;
            Assert.That(finHeight, Is.InRange(0.25f, 0.5f), "subtle fins");
            Assert.Less(p.FinTip.z, p.FinBaseBack.z, "fin tip swept back behind its base");
            // podstawa statecznika leży na krawędzi końca skrzydła (górna powierzchnia) — nie wisi w powietrzu
            foreach (var basePoint in new[] { p.FinBaseFront, p.FinBaseBack })
                Assert.Less(DistanceToSegment(basePoint, p.WingTipFront, p.WingTipBack), 0.02f, $"fin base {basePoint}");
            Assert.GreaterOrEqual(Vector3.Distance(p.FinBaseFront, p.FinBaseBack), 0.5f, "fin base spans the wing tip");
        }

        [Test]
        public void Wings_AreSweptBack_LikeAnArrowhead()
        {
            var p = Build();
            Assert.Less(p.WingTipFront.z, -0.7f, "the wing's leading edge sweeps far back — arrowhead silhouette");
            var v = AllVertices(p);
            Assert.GreaterOrEqual(v.Max(q => q.z), 2.6f, "long, sharp nose");
        }

        static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(point, a + ab * t);
        }

        [Test]
        public void Nose_PointsForward_EnginesAtRear()
        {
            var p = Build();
            var v = AllVertices(p);
            var nose = v.OrderByDescending(q => q.z).First();

            Assert.AreEqual(0f, nose.x, 1e-4f, "nose on the centre line");
            Assert.Greater(nose.z, 1.5f);
            foreach (var nozzle in p.EngineNozzles) Assert.Less(nozzle.z, -1.2f);
            Assert.AreEqual(-p.EngineNozzles[0].x, p.EngineNozzles[1].x, 1e-4f, "engines symmetric");
        }

        [Test]
        public void EngineGlow_FacesBackwards()
        {
            var engines = Build().Engines;
            foreach (var n in engines.normals) Assert.Less(n.z, -0.9f);
        }

        [Test]
        public void Ship_IsLowPoly()
        {
            int triangles = Build().All.Sum(m => m.triangles.Length / 3);
            Assert.That(triangles, Is.InRange(40, 400));
        }

        [Test]
        public void Build_Scale_ScalesUniformly()
        {
            var normal = AllVertices(ShipMeshBuilder.Build(1f));
            var big = AllVertices(ShipMeshBuilder.Build(2f));

            Assert.AreEqual(normal.Length, big.Length);
            for (int i = 0; i < normal.Length; i++)
                Assert.Less(Vector3.Distance(normal[i] * 2f, big[i]), 1e-4f);
            Assert.Throws<ArgumentException>(() => ShipMeshBuilder.Build(0f));
        }
    }
}
