using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class ShipEffectsModelTests
    {
        static readonly VisualSettings S = new VisualSettings { dustPerSecondAtFullSpeed = 120f, dustFullSpeed = 60f, dustMaxHeight = 1.5f };

        [Test]
        public void Dust_GrowsWithSpeed_OnTheGround()
        {
            Assert.AreEqual(0f, ShipEffectsModel.DustRate(0f, 0f, S), 1e-4f);
            Assert.AreEqual(60f, ShipEffectsModel.DustRate(30f, 0f, S), 1e-3f);
            Assert.AreEqual(120f, ShipEffectsModel.DustRate(200f, 0f, S), 1e-3f, "capped");
        }

        [Test]
        public void Dust_FadesWithHeight_AndStopsHighUp()
        {
            Assert.Less(ShipEffectsModel.DustRate(60f, 0.75f, S), ShipEffectsModel.DustRate(60f, 0f, S));
            Assert.AreEqual(0f, ShipEffectsModel.DustRate(60f, 1.5f, S), 1e-4f);
            Assert.AreEqual(0f, ShipEffectsModel.DustRate(60f, 20f, S), 1e-4f);
        }

        [Test]
        public void Teleport_IsDetected_FromALargeSidewaysJump()
        {
            Assert.IsTrue(ShipEffectsModel.IsTeleport(previousX: 0f, x: 6.6f, dt: 0.02f, maxLateralSpeed: 40f));
            Assert.IsFalse(ShipEffectsModel.IsTeleport(0f, 0.5f, 0.02f, 40f), "normal steering");
        }
    }

    public class PlanetMeshBuilderTests
    {
        [Test]
        public void Planet_IsALowPolySphere()
        {
            var m = PlanetMeshBuilder.Build(radius: 100f, rings: 8, segments: 12);
            Assert.Greater(m.vertices.Length, 0);
            Assert.AreEqual(m.vertices.Length, m.triangles.Length);
            foreach (var v in m.vertices) Assert.AreEqual(100f, v.magnitude, 0.5f);
            for (int i = 0; i < m.vertices.Length; i++)
                Assert.Greater(Vector3.Dot(m.normals[i], m.vertices[i].normalized), 0.5f, "normals face outwards");
        }

        [Test]
        public void Ring_IsFlatDisc_AroundThePlanet()
        {
            var m = PlanetMeshBuilder.Ring(innerRadius: 140f, outerRadius: 220f, segments: 32);
            Assert.That(m.vertices.All(v => Mathf.Abs(v.y) < 1e-4f));
            Assert.That(m.vertices.All(v => new Vector2(v.x, v.z).magnitude >= 140f - 1e-3f &&
                                            new Vector2(v.x, v.z).magnitude <= 220f + 1e-3f));
        }
    }
}
