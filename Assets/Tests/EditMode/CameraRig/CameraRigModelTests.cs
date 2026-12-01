using System;
using NUnit.Framework;
using ToTheStars.Core.CameraRig;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.CameraRig
{
    public class CameraRigModelTests
    {
        const float Dt = 0.02f;

        static CameraRigSettings Settings() => new CameraRigSettings
        {
            baseDistance = 11f,
            distancePerSpeed = 0.08f,
            maxDistance = 16f,
            baseHeight = 4.5f,
            heightPerSpeed = 0.02f,
            maxHeight = 6f,
            lateralFollow = 0.9f,
            positionSmoothTime = 0.25f,
            lookAhead = 8f,
            lookHeight = 1f,
            lookSmoothTime = 0.15f,
            baseFov = 60f,
            fovPerSpeed = 0.25f,
            maxFov = 80f,
            speedSmoothTime = 0.5f,
            minClearance = 1.5f
        };

        static CameraRigModel Rig(Vector3 target, float speed = 0f)
        {
            var rig = new CameraRigModel(Settings());
            rig.Reset(target, speed);
            return rig;
        }

        static void Run(CameraRigModel rig, Vector3 target, float speed, float seconds, Func<float, float, float> ground = null)
        {
            int steps = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < steps; i++) rig.Step(target, speed, Dt, ground);
        }

        [Test]
        public void Constructor_NullSettings_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new CameraRigModel(null));
        }

        [Test]
        public void Reset_PlacesCameraBehindAndAboveTarget()
        {
            var rig = Rig(new Vector3(0f, 2f, 100f));

            Assert.AreEqual(0f, rig.Position.x, 1e-4f);
            Assert.AreEqual(2f + 4.5f, rig.Position.y, 1e-4f);
            Assert.AreEqual(100f - 11f, rig.Position.z, 1e-4f);
            Assert.Greater(rig.Forward.z, 0.9f);
        }

        [Test]
        public void TargetStill_CameraConvergesToDesiredOffset_WithStrongLateralFollow()
        {
            var target = new Vector3(20f, 3f, 50f);
            var rig = Rig(Vector3.zero);

            Run(rig, target, 0f, 5f);

            Assert.AreEqual(18f, rig.Position.x, 0.05f);
            Assert.AreEqual(7.5f, rig.Position.y, 0.05f);
            Assert.AreEqual(39f, rig.Position.z, 0.05f);
        }

        [Test]
        public void TargetStopsMovingSideways_CameraDoesNotJerk()
        {
            var rig = Rig(Vector3.zero, 30f);
            var target = Vector3.zero;
            Vector3 previousVelocity = rig.Velocity;
            Vector3 previousForward = rig.Forward;

            for (int i = 0; i < 150; i++)
            {
                // 1 s jazdy w bok z prędkością 15 m/s, potem nagłe zatrzymanie (najgorszy przypadek)
                if (i < 50) target.x += 15f * Dt;
                target.z += 30f * Dt;
                rig.Step(target, 30f, Dt);

                float dv = Mathf.Abs(rig.Velocity.x - previousVelocity.x);
                float turn = Vector3.Angle(previousForward, rig.Forward);
                Assert.LessOrEqual(dv, 1.0f, $"step {i}: lateral camera velocity jumped by {dv}");
                Assert.LessOrEqual(turn, 1.5f, $"step {i}: camera turned {turn}° in one step");

                previousVelocity = rig.Velocity;
                previousForward = rig.Forward;
            }
        }

        [Test]
        public void Distance_AndFov_GrowWithSpeed_AndAreClamped()
        {
            var target = new Vector3(0f, 0f, 100f);
            var slow = Rig(target, 0f); Run(slow, target, 0f, 5f);
            var fast = Rig(target, 0f); Run(fast, target, 40f, 5f);
            var insane = Rig(target, 0f); Run(insane, target, 1000f, 5f);

            Assert.Greater(fast.Distance, slow.Distance);
            Assert.Greater(fast.Fov, slow.Fov);
            Assert.AreEqual(11f, slow.Distance, 0.05f);
            Assert.AreEqual(60f, slow.Fov, 0.05f);
            Assert.LessOrEqual(insane.Distance, 16f + 1e-3f);
            Assert.LessOrEqual(insane.Fov, 80f + 1e-3f);
        }

        [Test]
        public void SpeedChange_ZoomsOutGradually()
        {
            var target = new Vector3(0f, 0f, 100f);
            var rig = Rig(target, 0f);

            rig.Step(target, 100f, Dt);

            Assert.Less(rig.Distance, 11f + 0.5f, "distance must not jump when speed jumps");
            Assert.Less(rig.Fov, 60f + 1f);
        }

        [Test]
        public void Camera_NeverGoesBelowGround()
        {
            Func<float, float, float> hill = (x, z) => 30f + 5f * Mathf.Sin(z * 0.1f);
            var rig = Rig(new Vector3(0f, 0f, 0f));
            var target = new Vector3(0f, 0f, 0f);

            for (int i = 0; i < 200; i++)
            {
                target.z += 20f * Dt;
                rig.Step(target, 20f, Dt, hill);
                Assert.GreaterOrEqual(rig.Position.y, hill(rig.Position.x, rig.Position.z) + 1.5f - 1e-3f, $"step {i}");
            }
        }

        [Test]
        public void Step_IsFrameRateIndependent()
        {
            var a = Rig(Vector3.zero, 20f);
            var b = Rig(Vector3.zero, 20f);

            for (int i = 0; i < 60; i++)
            {
                float t = (i + 1) / 30f;
                a.Step(new Vector3(10f * Mathf.Sin(t), 0f, 20f * t), 20f, 1f / 30f);
            }
            for (int i = 0; i < 240; i++)
            {
                float t = (i + 1) / 120f;
                b.Step(new Vector3(10f * Mathf.Sin(t), 0f, 20f * t), 20f, 1f / 120f);
            }

            Assert.Less(Vector3.Distance(a.Position, b.Position), 0.15f);
            Assert.Less(Vector3.Angle(a.Forward, b.Forward), 1f);
        }
    }
}
