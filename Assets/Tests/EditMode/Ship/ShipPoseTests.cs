using NUnit.Framework;
using ToTheStars.Core.Ship;

namespace ToTheStars.Tests.EditMode.Ship
{
    public class ShipPoseTests
    {
        static ShipVisualSettings S() => new ShipVisualSettings
        {
            hoverHeight = 0.6f,
            bobAmplitude = 0.08f,
            bobFrequency = 1.5f,
            maxBankAngle = 28f,
            maxPitchDown = 22f,
            maxPitchUp = 30f,
            engineIdle = 0.35f,
            engineFullSpeed = 80f
        };

        [Test]
        public void TargetRoll_IsZero_WithoutLateralSpeed()
        {
            Assert.AreEqual(0f, ShipPose.TargetRoll(0f, 16f, S()), 1e-5f);
        }

        [Test]
        public void TargetRoll_LeansIntoTurn()
        {
            // obrót dodatni wokół osi z podnosi prawe skrzydło — w skręcie w prawo prawe skrzydło idzie w dół
            Assert.Less(ShipPose.TargetRoll(8f, 16f, S()), 0f);
            Assert.Greater(ShipPose.TargetRoll(-8f, 16f, S()), 0f);
            Assert.AreEqual(-14f, ShipPose.TargetRoll(8f, 16f, S()), 1e-4f);
        }

        [Test]
        public void TargetRoll_IsClampedToMaxBank()
        {
            Assert.AreEqual(-28f, ShipPose.TargetRoll(100f, 16f, S()), 1e-4f);
            Assert.AreEqual(28f, ShipPose.TargetRoll(-100f, 16f, S()), 1e-4f);
        }

        [Test]
        public void HoverOffset_OscillatesAroundHoverHeight_OnGround()
        {
            float min = float.MaxValue, max = float.MinValue;
            for (float t = 0f; t < 2f; t += 0.01f)
            {
                float h = ShipPose.HoverOffset(t, airborne: false, S());
                min = System.Math.Min(min, h);
                max = System.Math.Max(max, h);
            }

            Assert.AreEqual(0.6f - 0.08f, min, 0.01f);
            Assert.AreEqual(0.6f + 0.08f, max, 0.01f);
        }

        [Test]
        public void MenuBob_IsSlower_ThanTheRunBob()
        {
            var s = S();
            Assert.AreEqual(1.5f, ShipPose.BobFrequency(inMenu: false, s), 1e-5f);
            Assert.Less(ShipPose.BobFrequency(inMenu: true, s), 0.5f * s.bobFrequency, "calm, slow bobbing while the ship waits");
            Assert.AreEqual(s.menuBobFrequency, ShipPose.BobFrequency(true, s), 1e-5f);
        }

        [Test]
        public void BobPhase_Accumulates_SoChangingSpeedDoesNotJump()
        {
            // faza rośnie o 2π·f·dt — zmiana częstotliwości (menu → jazda) nie przeskakuje wysokości statku
            float phase = ShipPose.AdvanceBob(1f, dt: 0.1f, frequency: 0.5f);
            Assert.AreEqual(1f + 2f * UnityEngine.Mathf.PI * 0.5f * 0.1f, phase, 1e-5f);
            float before = ShipPose.HoverOffsetAtPhase(phase, airborne: false, S());
            float after = ShipPose.HoverOffsetAtPhase(ShipPose.AdvanceBob(phase, 0.001f, 1.5f), false, S());
            Assert.AreEqual(before, after, 0.002f, "no jump when the frequency changes");
            Assert.AreEqual(0.6f, ShipPose.HoverOffsetAtPhase(2.3f, airborne: true, S()), 1e-5f, "no bobbing in the air");
            Assert.AreEqual(0.6f + 0.08f, ShipPose.HoverOffsetAtPhase(0.5f * UnityEngine.Mathf.PI, false, S()), 1e-5f);
        }

        [Test]
        public void HoverOffset_InAir_HasNoBobbing()
        {
            Assert.AreEqual(0.6f, ShipPose.HoverOffset(0.37f, airborne: true, S()), 1e-5f);
        }

        [Test]
        public void TargetPitch_FollowsFlightPath()
        {
            var s = S();
            // w Unity dodatni kąt wokół osi x = dziób w dół
            Assert.AreEqual(0f, ShipPose.TargetPitch(0f, 20f, s), 1e-4f);
            Assert.AreEqual(11.31f, ShipPose.TargetPitch(-4f, 20f, s), 0.01f, "descending → nose down");
            Assert.AreEqual(-11.31f, ShipPose.TargetPitch(4f, 20f, s), 0.01f, "climbing → nose up");
        }

        [Test]
        public void TargetPitch_IsClamped_SoDivingNeverLooksWeird()
        {
            var s = S();
            Assert.AreEqual(22f, ShipPose.TargetPitch(-60f, 10f, s), 1e-4f);
            Assert.AreEqual(-30f, ShipPose.TargetPitch(60f, 10f, s), 1e-4f);
        }

        [Test]
        public void EngineIntensity_GrowsWithSpeed_AndIsClamped()
        {
            var s = S();
            Assert.AreEqual(0.35f, ShipPose.EngineIntensity(0f, s), 1e-5f);
            Assert.Greater(ShipPose.EngineIntensity(40f, s), ShipPose.EngineIntensity(10f, s));
            Assert.AreEqual(1f, ShipPose.EngineIntensity(500f, s), 1e-5f);
        }
    }
}
