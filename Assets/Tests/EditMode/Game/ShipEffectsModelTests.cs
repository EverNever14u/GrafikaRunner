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
}
