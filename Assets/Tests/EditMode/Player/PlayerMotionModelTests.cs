using System;
using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Player
{
    public class PlayerMotionModelTests
    {
        const float Dt = 0.02f;

        static MotionSettings Settings(float drag = 0f) => new MotionSettings
        {
            gravity = 20f,
            diveGravityMultiplier = 2.5f,
            linearDrag = drag,
            startSpeed = 10f,
            minForwardSpeed = 4f,
            maxSpeed = 100f,
            lateralSpeed = 8f,
            trackHalfWidth = 12f
        };

        static readonly PlayerInput NoInput = new PlayerInput(0f, false);
        static readonly PlayerInput Dive = new PlayerInput(0f, true);

        static PlayerState Grounded(IHeightProfile p, float z, float speed)
        {
            float slope = p.Slope(z);
            float cos = 1f / (float)Math.Sqrt(1 + slope * slope);
            return new PlayerState(0f, p.Height(z), z, speed * cos, speed * cos * slope, false);
        }

        static PlayerState Run(PlayerMotionModel m, PlayerState s, PlayerInput input, float seconds)
        {
            int steps = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < steps; i++) s = m.Step(s, input, Dt);
            return s;
        }

        // ---------- konstrukcja / start ----------

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new PlayerMotionModel((IHeightProfile)null, Settings()));
            Assert.Throws<ArgumentNullException>(() => new PlayerMotionModel((ITerrainField)null, Settings()));
            Assert.Throws<ArgumentNullException>(() => new PlayerMotionModel(new LinearProfile(0f), null));
        }

        [Test]
        public void CreateStartState_IsGroundedOnSurfaceWithStartSpeed()
        {
            var p = new LinearProfile(0f);
            var s = new PlayerMotionModel(p, Settings()).CreateStartState(5f);

            Assert.IsFalse(s.Airborne);
            Assert.AreEqual(5f, s.Z, 1e-5f);
            Assert.AreEqual(0f, s.X, 1e-5f);
            Assert.AreEqual(p.Height(5f), s.Y, 1e-5f);
            Assert.AreEqual(10f, s.Speed, 1e-4f);
        }

        // ---------- jazda po ziemi ----------

        [Test]
        public void Step_OnFlatWithoutDrag_KeepsSpeed()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, Grounded(p, 0f, 10f), NoInput, 2f);

            Assert.AreEqual(10f, s.Speed, 1e-3f);
            Assert.AreEqual(20f, s.Z, 0.05f);
        }

        [Test]
        public void Step_OnFlatWithDrag_SlowsDownButNotBelowMinForwardSpeed()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(p, Settings(drag: 0.5f));

            var after1s = Run(m, Grounded(p, 0f, 10f), NoInput, 1f);
            var after60s = Run(m, after1s, NoInput, 59f);

            Assert.Less(after1s.Speed, 10f);
            Assert.AreEqual(4f, after60s.ForwardSpeed, 1e-3f);
        }

        [Test]
        public void Step_OnDownhill_IncreasesSpeed()
        {
            var p = new LinearProfile(-0.5f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, Grounded(p, 0f, 10f), NoInput, 1f);

            Assert.Greater(s.Speed, 10f);
            Assert.IsFalse(s.Airborne);
        }

        [Test]
        public void Step_WithDive_OnDownhill_AcceleratesMoreThanWithout()
        {
            var p = new LinearProfile(-0.5f);
            var m = new PlayerMotionModel(p, Settings());

            var normal = Run(m, Grounded(p, 0f, 10f), NoInput, 1f);
            var dived = Run(m, Grounded(p, 0f, 10f), Dive, 1f);

            Assert.Greater(dived.Speed, normal.Speed);
        }

        [Test]
        public void Step_OnUphill_DecreasesSpeed()
        {
            var p = new LinearProfile(0.5f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, Grounded(p, 0f, 20f), NoInput, 0.5f);

            Assert.Less(s.Speed, 20f);
        }

        [Test]
        public void Step_OnSteepUphill_NeverGoesBackwards()
        {
            var p = new LinearProfile(3f);
            var m = new PlayerMotionModel(p, Settings());
            var s = Grounded(p, 0f, 10f);

            for (int i = 0; i < 1000; i++)
            {
                float previousZ = s.Z;
                s = m.Step(s, Dive, Dt);
                Assert.Greater(s.Z, previousZ, $"step {i}");
                Assert.GreaterOrEqual(s.ForwardSpeed, 4f - 1e-4f, $"step {i}");
            }
        }

        [Test]
        public void Step_Grounded_StaysExactlyOnSurface()
        {
            var p = new SineProfile(2f, 60f);
            var m = new PlayerMotionModel(p, Settings());
            var s = Grounded(p, 0f, 6f);

            for (int i = 0; i < 300; i++)
            {
                s = m.Step(s, Dive, Dt);
                Assert.IsFalse(s.Airborne, $"step {i}");
                Assert.AreEqual(p.Height(s.Z), s.Y, 1e-4f, $"step {i}");
            }
        }

        [Test]
        public void Step_SpeedNeverExceedsMax()
        {
            var p = new LinearProfile(-2f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, Grounded(p, 0f, 10f), Dive, 30f);

            Assert.LessOrEqual(s.Speed, 100f + 1e-3f);
        }

        // ---------- odrywanie się i lot ----------

        [Test]
        public void Step_FastOverCrest_Launches()
        {
            var p = new SineProfile(4f, 40f); // grzbiet w z = 10
            var m = new PlayerMotionModel(p, Settings());
            var s = Grounded(p, 0f, 30f);

            bool launched = false;
            for (int i = 0; i < 100 && !launched; i++)
            {
                s = m.Step(s, NoInput, Dt);
                launched = s.Airborne;
            }

            Assert.IsTrue(launched);
        }

        [Test]
        public void Step_SlowOverCrest_StaysGrounded()
        {
            var p = new SineProfile(4f, 40f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, Grounded(p, 0f, 5f), NoInput, 2f);

            Assert.IsFalse(s.Airborne);
        }

        [Test]
        public void Step_AtSharpRampEnd_Launches()
        {
            var p = new RampThenFlatProfile(1f, 20f);
            var m = new PlayerMotionModel(p, Settings());
            var s = Grounded(p, 15f, 25f);

            s = Run(m, s, NoInput, 0.4f);

            Assert.IsTrue(s.Airborne);
            Assert.Greater(s.Y, p.Height(s.Z));
        }

        [Test]
        public void Step_InAir_FollowsParabola()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(p, Settings());
            var s = new PlayerState(0f, 10f, 0f, 10f, 5f, true);

            s = Run(m, s, NoInput, 1f);

            Assert.IsTrue(s.Airborne);
            Assert.AreEqual(10f, s.Z, 0.05f);
            Assert.AreEqual(10f + 5f - 0.5f * 20f, s.Y, 0.1f);
        }

        [Test]
        public void Step_DiveInAir_FallsFaster()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(p, Settings());
            var start = new PlayerState(0f, 50f, 0f, 10f, 0f, true);

            var normal = Run(m, start, NoInput, 0.5f);
            var dived = Run(m, start, Dive, 0.5f);

            Assert.Less(dived.Y, normal.Y);
        }

        [Test]
        public void Step_InAir_EventuallyLandsOnSurface()
        {
            var p = new SineProfile(2f, 60f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, new PlayerState(0f, 15f, 0f, 10f, 0f, true), NoInput, 3f);

            Assert.IsFalse(s.Airborne);
            Assert.AreEqual(p.Height(s.Z), s.Y, 1e-4f);
        }

        [Test]
        public void Landing_AlignedWithDownslope_KeepsMoreSpeedThanLandingOnUpslope()
        {
            var down = new LinearProfile(-0.5f);
            var up = new LinearProfile(0.5f);
            var falling = new PlayerState(0f, 0.05f, 0f, 10f, -8f, true);

            var onDown = new PlayerMotionModel(down, Settings()).Step(falling, NoInput, Dt);
            var onUp = new PlayerMotionModel(up, Settings()).Step(falling, NoInput, Dt);

            Assert.IsFalse(onDown.Airborne);
            Assert.IsFalse(onUp.Airborne);
            Assert.Greater(onDown.Speed, onUp.Speed);
        }

        // ---------- determinizm ----------

        [Test]
        public void Step_IsIndependentOfStepSubdivision()
        {
            var p = new SineProfile(3f, 50f);
            var m = new PlayerMotionModel(p, Settings(drag: 0.05f));
            var start = Grounded(p, 0f, 15f);

            var coarse = start;
            for (int i = 0; i < 50; i++) coarse = m.Step(coarse, NoInput, 0.1f);
            var fine = start;
            for (int i = 0; i < 500; i++) fine = m.Step(fine, NoInput, 0.01f);

            Assert.AreEqual(fine.Z, coarse.Z, 0.05f);
            Assert.AreEqual(fine.Y, coarse.Y, 0.05f);
            Assert.AreEqual(fine.Speed, coarse.Speed, 0.05f);
        }

        // ---------- ruch boczny ----------

        [Test]
        public void Step_LateralInput_MovesSideways()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, Grounded(p, 0f, 10f), new PlayerInput(1f, false), 0.5f);

            Assert.AreEqual(4f, s.X, 0.05f);
        }

        [Test]
        public void Step_LateralInput_ClampedToTrackWidth()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(p, Settings());

            var right = Run(m, Grounded(p, 0f, 10f), new PlayerInput(1f, false), 10f);
            var left = Run(m, Grounded(p, 0f, 10f), new PlayerInput(-1f, false), 10f);

            Assert.AreEqual(12f, right.X, 1e-4f);
            Assert.AreEqual(-12f, left.X, 1e-4f);
        }

        [Test]
        public void Step_LateralInputAboveOne_IsClamped()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(p, Settings());

            var s = Run(m, Grounded(p, 0f, 10f), new PlayerInput(5f, false), 0.5f);

            Assert.AreEqual(4f, s.X, 0.05f);
        }

        // ---------- integracja z prawdziwym terenem ----------

        [Test]
        public void Simulation_OnRandomTracks_AlwaysReachesMountainWithoutInput()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var profile = new DuneField(new DuneFieldSettings(), seed);
                var m = new PlayerMotionModel(profile, Settings(drag: 0.02f));
                var s = m.CreateStartState(0f);

                float t = 0f;
                while (s.Z < profile.MountainStart && t < 600f)
                {
                    float previousZ = s.Z;
                    s = m.Step(s, NoInput, Dt);
                    Assert.Greater(s.Z, previousZ, $"seed={seed} t={t}");
                    t += Dt;
                }

                Assert.GreaterOrEqual(s.Z, profile.MountainStart, $"seed={seed} stuck at z={s.Z}");
            }
        }
    }
}
