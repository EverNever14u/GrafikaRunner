using System;
using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Player
{
    public class PlayerMotionModelTests
    {
        const float Dt = 0.02f;

        static MotionSettings Settings(float drag = 0f, float quadraticDrag = 0f) => new MotionSettings
        {
            gravity = 20f,
            diveGravityMultiplier = 4f,
            dashSpeed = 30f,
            dashDuration = 0.2f,
            dashCooldown = 1.5f,
            linearDrag = drag,
            quadraticDrag = quadraticDrag,
            startSpeed = 10f,
            minForwardSpeed = 4f,
            maxSpeed = 100f,
            lateralAcceleration = 60f,
            lateralDamping = 4f,
            maxLateralSpeed = 15f,
            lateralSlopeInfluence = 0.3f,
            airControl = 0.5f,
            trackHalfWidth = 12f
        };

        static readonly PlayerInput NoInput = new PlayerInput(0f, false);
        static readonly PlayerInput Dive = new PlayerInput(0f, true);
        static readonly PlayerInput Right = new PlayerInput(1f, false);

        /// <summary>Model z realistyczną grawitacją na zboczu — do testów czystej fizyki (bez boostu).</summary>
        static PlayerMotionModel Physics(IHeightProfile p, MotionSettings s = null) =>
            new PlayerMotionModel(new ProfileField(p, (s ?? Settings()).trackHalfWidth), s ?? Settings(), new RealisticSlope());

        static PlayerMotionModel Boosted(IHeightProfile p, MotionSettings s = null) =>
            new PlayerMotionModel(new ProfileField(p, (s ?? Settings()).trackHalfWidth), s ?? Settings(),
                new ContinuousSlopeBoost(new BoostSettings { uphillBoost = 1.4f, downhillFactor = 0.6f }));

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

        class ConstantBoost : IBoostModel
        {
            readonly float value;
            public ConstantBoost(float value) => this.value = value;
            public float Acceleration(in BoostContext context, float dt) => context.Airborne ? 0f : value;
        }

        static readonly ProgressionSettings Progression = new ProgressionSettings
        {
            speedAtStart = 25f, speedAtEnd = 75f, responsiveness = 1.5f, uphillSlowdown = 0.25f, downhillPush = 0.25f
        };

        static PlayerMotionModel Progressive(IHeightProfile p, float trackLength = 5000f) =>
            new PlayerMotionModel(new ProfileField(p, 12f), Settings(drag: 0.02f, quadraticDrag: 0.0015f),
                new ProgressiveSpeed(Progression, trackLength));

        // ---------- prędkość rosnąca z postępem ----------

        [Test]
        public void Progressive_OnFlat_ReachesTargetSpeedForCurrentProgress()
        {
            var p = new LinearProfile(0f);
            var settings = Settings(drag: 0.02f, quadraticDrag: 0.0015f);
            settings.maxSpeed = 200f;
            var m = new PlayerMotionModel(new ProfileField(p, 12f), settings, new ProgressiveSpeed(Progression, 5000f));

            var early = Run(m, Grounded(p, 0f, 10f), NoInput, 6f);
            var late = Run(m, Grounded(p, 4000f, 10f), NoInput, 6f);

            Assert.AreEqual(25f + 50f * early.Z / 5000f, early.Speed, 1.5f, "near the start");
            Assert.AreEqual(25f + 50f * late.Z / 5000f, late.Speed, 1.5f, "near the end — faster");
            Assert.Greater(late.Speed, early.Speed + 30f);
        }

        [Test]
        public void Progressive_Uphill_DoesNotSlowDownMuch()
        {
            var p = new LinearProfile(0.4f);

            var s = Run(Progressive(p), Grounded(p, 0f, 25f), NoInput, 2f);

            Assert.Greater(s.Speed, 25f * 0.8f);
        }

        [Test]
        public void Progressive_Simulation_GetsFasterAlongRealTrack()
        {
            var field = new DuneField(new DuneFieldSettings(), 2);
            var m = new PlayerMotionModel(field, new MotionSettings(), new ProgressiveSpeed(new ProgressionSettings(), field.TrackEnd));
            var s = m.CreateStartState(0f);

            float firstKmTime = 0f, lastKmTime = 0f, t = 0f;
            while (s.Z < field.MountainStart && t < 1000f)
            {
                s = m.Step(s, NoInput, Dt);
                t += Dt;
                if (s.Z < 1000f) firstKmTime += Dt;
                else if (s.Z > field.MountainStart - 1000f) lastKmTime += Dt;
            }

            Assert.GreaterOrEqual(s.Z, field.MountainStart);
            Assert.Less(lastKmTime, firstKmTime * 0.7f, $"first km {firstKmTime:F1} s, last km {lastKmTime:F1} s");
        }

        // ---------- konstrukcja / start ----------

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            var field = new ProfileField(new LinearProfile(0f), 12f);
            Assert.Throws<ArgumentNullException>(() => new PlayerMotionModel(null, Settings(), new RealisticSlope()));
            Assert.Throws<ArgumentNullException>(() => new PlayerMotionModel(field, null, new RealisticSlope()));
            Assert.Throws<ArgumentNullException>(() => new PlayerMotionModel(field, Settings(), null));
        }

        [Test]
        public void CreateStartState_IsGroundedOnSurfaceWithStartSpeed()
        {
            var p = new LinearProfile(0f);
            var s = Physics(p).CreateStartState(5f);

            Assert.IsFalse(s.Airborne);
            Assert.AreEqual(5f, s.Z, 1e-5f);
            Assert.AreEqual(0f, s.X, 1e-5f);
            Assert.AreEqual(0f, s.VX, 1e-5f);
            Assert.AreEqual(p.Height(5f), s.Y, 1e-5f);
            Assert.AreEqual(10f, s.Speed, 1e-4f);
        }

        // ---------- boost (strategia) ----------

        [Test]
        public void Step_UsesInjectedBoostModel()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(new ProfileField(p, 12f), Settings(), new ConstantBoost(5f));

            var s = Run(m, Grounded(p, 0f, 10f), NoInput, 1f);

            Assert.AreEqual(15f, s.Speed, 1e-2f);
        }

        [Test]
        public void Step_OnUphill_WithContinuousBoost_IncreasesSpeed()
        {
            var p = new LinearProfile(0.5f);

            var s = Run(Boosted(p), Grounded(p, 0f, 20f), NoInput, 0.5f);

            Assert.Greater(s.Speed, 20f);
        }

        [Test]
        public void Step_OnDownhill_WithContinuousBoost_IncreasesSpeedLessThanUphill()
        {
            var up = new LinearProfile(0.5f);
            var down = new LinearProfile(-0.5f);

            var onUp = Run(Boosted(up), Grounded(up, 0f, 20f), NoInput, 0.5f);
            var onDown = Run(Boosted(down), Grounded(down, 0f, 20f), NoInput, 0.5f);

            Assert.Greater(onDown.Speed, 20f);
            Assert.Greater(onUp.Speed, onDown.Speed);
        }

        [Test]
        public void Step_OnConstantSlope_ConvergesToTerminalSpeed()
        {
            const float k = 0.002f;
            var p = new LinearProfile(0.3f);
            var settings = Settings(quadraticDrag: k);
            settings.maxSpeed = 1000f;

            var s = Run(Boosted(p, settings), Grounded(p, 0f, 10f), NoInput, 60f);

            float sin = 0.3f / (float)Math.Sqrt(1 + 0.09);
            float terminal = (float)Math.Sqrt(1.4f * 20f * sin / k);
            Assert.AreEqual(terminal, s.Speed, terminal * 0.02f);
        }

        [Test]
        public void Step_InAir_NoBoost()
        {
            var p = new LinearProfile(0f);
            var m = new PlayerMotionModel(new ProfileField(p, 12f), Settings(), new ConstantBoost(50f));
            var flying = new PlayerState(0f, 30f, 0f, 10f, 0f, true);

            var s = Run(m, flying, NoInput, 0.5f);

            Assert.IsTrue(s.Airborne);
            Assert.AreEqual(10f, s.VZ, 1e-4f);
        }

        // ---------- czysta fizyka (RealisticSlope) ----------

        [Test]
        public void Step_OnFlatWithoutDrag_KeepsSpeed()
        {
            var p = new LinearProfile(0f);

            var s = Run(Physics(p), Grounded(p, 0f, 10f), NoInput, 2f);

            Assert.AreEqual(10f, s.Speed, 1e-3f);
            Assert.AreEqual(20f, s.Z, 0.05f);
        }

        [Test]
        public void Step_OnFlatWithDrag_SlowsDownButNotBelowMinForwardSpeed()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p, Settings(drag: 0.5f, quadraticDrag: 0.01f));

            var after1s = Run(m, Grounded(p, 0f, 10f), NoInput, 1f);
            var after60s = Run(m, after1s, NoInput, 59f);

            Assert.Less(after1s.Speed, 10f);
            Assert.AreEqual(4f, after60s.ForwardSpeed, 1e-3f);
        }

        [Test]
        public void Step_OnDownhill_IncreasesSpeed()
        {
            var p = new LinearProfile(-0.5f);

            var s = Run(Physics(p), Grounded(p, 0f, 10f), NoInput, 1f);

            Assert.Greater(s.Speed, 10f);
            Assert.IsFalse(s.Airborne);
        }

        [Test]
        public void Step_WithRealisticSlope_OnUphill_DecreasesSpeed()
        {
            var p = new LinearProfile(0.5f);

            var s = Run(Physics(p), Grounded(p, 0f, 20f), NoInput, 0.5f);

            Assert.Less(s.Speed, 20f);
        }

        [Test]
        public void Step_OnSteepUphill_NeverGoesBackwards()
        {
            var p = new LinearProfile(3f);
            var m = Physics(p);
            var s = Grounded(p, 0f, 10f);

            for (int i = 0; i < 1000; i++)
            {
                float previousZ = s.Z;
                s = m.Step(s, NoInput, Dt);
                Assert.Greater(s.Z, previousZ, $"step {i}");
                Assert.GreaterOrEqual(s.ForwardSpeed, 4f - 1e-4f, $"step {i}");
            }
        }

        [Test]
        public void Step_Grounded_StaysExactlyOnSurface()
        {
            var p = new SineProfile(2f, 60f);
            var m = Physics(p);
            var s = Grounded(p, 0f, 6f);

            for (int i = 0; i < 300; i++)
            {
                s = m.Step(s, NoInput, Dt);
                Assert.IsFalse(s.Airborne, $"step {i}");
                Assert.AreEqual(p.Height(s.Z), s.Y, 1e-4f, $"step {i}");
            }
        }

        [Test]
        public void Step_SpeedNeverExceedsMax()
        {
            var p = new LinearProfile(-2f);

            var s = Run(Boosted(p), Grounded(p, 0f, 10f), NoInput, 30f);

            Assert.LessOrEqual(s.Speed, 100f + 1e-3f);
        }

        // ---------- odrywanie się i lot ----------

        [Test]
        public void Step_FastOverCrest_Launches()
        {
            var p = new SineProfile(4f, 40f); // grzbiet w z = 10
            var m = Physics(p);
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

            var s = Run(Physics(p), Grounded(p, 0f, 5f), NoInput, 2f);

            Assert.IsFalse(s.Airborne);
        }

        [Test]
        public void Step_DivePressedOnGround_DoesNothing_CrestLaunchesTheSame()
        {
            var p = new SineProfile(4f, 40f); // krzywizna na grzbiecie ≈ 0.099 → oderwanie od ~14 m/s
            var m = Physics(p);

            // obserwujemy co podkrok: krótki podskok może trwać krócej niż jeden krok 0.02 s
            const float step = PlayerMotionModel.Substep;
            var normal = Grounded(p, 8f, 18f);
            var pressed = Grounded(p, 8f, 18f);
            bool normalLaunched = false, pressedLaunched = false;
            for (int i = 0; i < 100; i++)
            {
                normal = m.Step(normal, NoInput, step);
                pressed = m.Step(pressed, pressed.Airborne ? NoInput : Dive, step);
                normalLaunched |= normal.Airborne;
                pressedLaunched |= pressed.Airborne;
                if (!pressed.Airborne) Assert.IsFalse(pressed.Diving, "dive cannot start on the ground");
            }

            Assert.IsTrue(normalLaunched);
            Assert.IsTrue(pressedLaunched, "no ground 'dive' sticking the ship to crests anymore");
        }

        [Test]
        public void Dive_OneClick_ContinuesUntilLanding()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p);
            var start = new PlayerState(0f, 50f, 0f, 10f, 0f, true);

            var dived = m.Step(start, Dive, Dt);            // jedno kliknięcie
            Assert.IsTrue(dived.Diving);
            var normal = start;
            for (int i = 0; i < 25; i++)
            {
                dived = m.Step(dived, NoInput, Dt);         // bez trzymania
                normal = m.Step(normal, NoInput, Dt);
            }
            Assert.IsTrue(dived.Diving, "dive continues without holding the button");
            Assert.Less(dived.Y, normal.Y, "diving falls faster");

            dived = Run(m, dived, NoInput, 5f);
            Assert.IsFalse(dived.Airborne);
            Assert.IsFalse(dived.Diving, "dive ends on landing");
        }

        [Test]
        public void Dive_CancelsUpwardMomentum()
        {
            var p = new LinearProfile(0f);
            var rising = new PlayerState(0f, 20f, 0f, 10f, 12f, true);

            var s = Physics(p).Step(rising, Dive, Dt);

            Assert.LessOrEqual(s.VY, 0f);
        }

        [Test]
        public void Step_AtSharpRampEnd_Launches()
        {
            var p = new RampThenFlatProfile(1f, 20f);

            var s = Run(Physics(p), Grounded(p, 15f, 25f), NoInput, 0.4f);

            Assert.IsTrue(s.Airborne);
            Assert.Greater(s.Y, p.Height(s.Z));
        }

        [Test]
        public void Step_InAir_FollowsParabola()
        {
            var p = new LinearProfile(0f);
            var s = new PlayerState(0f, 10f, 0f, 10f, 5f, true);

            s = Run(Physics(p), s, NoInput, 1f);

            Assert.IsTrue(s.Airborne);
            Assert.AreEqual(10f, s.Z, 0.05f);
            Assert.AreEqual(10f + 5f - 0.5f * 20f, s.Y, 0.1f);
        }

        // ---------- dash w bok ----------

        static readonly PlayerInput DashRight = new PlayerInput(0f, false, dash: 1);
        static readonly PlayerInput DashLeft = new PlayerInput(0f, false, dash: -1);

        [Test]
        public void Dash_MovesQuicklySideways_ByDashSpeedTimesDuration()
        {
            var p = new LinearProfile(0f);
            var settings = WideTrack();
            var m = Physics(p, settings);

            var s = m.Step(Grounded(p, 0f, 10f), DashRight, Dt);
            s = Run(m, s, NoInput, settings.dashDuration - Dt);

            Assert.AreEqual(settings.dashSpeed * settings.dashDuration, s.X, 0.3f);
        }

        [Test]
        public void Dash_EndsSmoothlyIntoNormalLateralSpeed()
        {
            var p = new LinearProfile(0f);
            var settings = WideTrack();
            var m = Physics(p, settings);

            var s = m.Step(Grounded(p, 0f, 10f), DashLeft, Dt);
            s = Run(m, s, NoInput, settings.dashDuration + 0.05f);

            Assert.AreEqual(0f, s.DashTimeLeft, 1e-5f);
            Assert.GreaterOrEqual(s.VX, -settings.maxLateralSpeed - 1e-3f, "after the dash lateral speed is back within normal limits");
            s = Run(m, s, NoInput, 2f);
            Assert.Less(Math.Abs(s.VX), 0.5f);
        }

        [Test]
        public void Dash_Cooldown_BlocksSecondDash_UntilItExpires()
        {
            var p = new LinearProfile(0f);
            var settings = WideTrack();
            var m = Physics(p, settings);

            var s = m.Step(Grounded(p, 0f, 10f), DashRight, Dt);
            s = Run(m, s, NoInput, 0.5f);
            float xBefore = s.X;
            s = m.Step(s, DashRight, Dt);
            Assert.AreEqual(0f, s.DashTimeLeft, 1e-5f, "dash on cooldown must be ignored");

            s = Run(m, s, NoInput, settings.dashCooldown);
            s = m.Step(s, DashRight, Dt);
            Assert.Greater(s.DashTimeLeft, 0f, "dash available again after cooldown");
            Assert.Greater(s.X, xBefore);
        }

        [Test]
        public void Dash_StopsAtTrackEdge()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p); // pas ±12 m
            var start = new PlayerState(11f, 0f, 0f, 10f, 0f, false);

            var s = m.Step(start, DashRight, Dt);
            s = Run(m, s, NoInput, 0.5f);

            Assert.LessOrEqual(s.X, 12f + 1e-4f);
        }

        [Test]
        public void Dash_WorksInAir()
        {
            var p = new LinearProfile(0f);
            var settings = WideTrack();
            var m = Physics(p, settings);
            var flying = new PlayerState(0f, 30f, 0f, 10f, 0f, true);

            var s = m.Step(flying, DashLeft, Dt);
            s = Run(m, s, NoInput, settings.dashDuration - Dt);

            Assert.IsTrue(s.Airborne);
            Assert.AreEqual(-settings.dashSpeed * settings.dashDuration, s.X, 0.3f);
        }

        [Test]
        public void Events_AreAppliedOncePerStep_EvenWithManySubsteps()
        {
            var p = new LinearProfile(0f);
            var settings = WideTrack();
            var m = Physics(p, settings);

            var s = m.Step(Grounded(p, 0f, 10f), DashRight, 0.1f);

            Assert.AreEqual(settings.dashDuration - 0.1f, s.DashTimeLeft, 1e-4f);
            Assert.AreEqual(settings.dashCooldown - 0.1f, s.DashCooldownLeft, 1e-4f);
        }

        [Test]
        public void Step_InAir_EventuallyLandsOnSurface()
        {
            var p = new SineProfile(2f, 60f);

            var s = Run(Physics(p), new PlayerState(0f, 15f, 0f, 10f, 0f, true), NoInput, 3f);

            Assert.IsFalse(s.Airborne);
            Assert.AreEqual(p.Height(s.Z), s.Y, 1e-4f);
        }

        [Test]
        public void Landing_AlignedWithDownslope_KeepsMoreSpeedThanLandingOnUpslope()
        {
            var down = new LinearProfile(-0.5f);
            var up = new LinearProfile(0.5f);
            var falling = new PlayerState(0f, 0.05f, 0f, 10f, -8f, true);

            var onDown = Physics(down).Step(falling, NoInput, Dt);
            var onUp = Physics(up).Step(falling, NoInput, Dt);

            Assert.IsFalse(onDown.Airborne);
            Assert.IsFalse(onUp.Airborne);
            Assert.Greater(onDown.Speed, onUp.Speed);
        }

        [Test]
        public void Landing_ProjectsVelocityOntoTangentPlane()
        {
            // zbocze opadające w bok (h = -0.5·x): lądowanie z prędkością w dół daje prędkość w bok, w dół zbocza
            var field = new TiltedField(-0.5f, 0f);
            var m = new PlayerMotionModel(field, Settings(), new RealisticSlope());
            var falling = new PlayerState(0f, 0.05f, 0f, 10f, -8f, true);

            var s = m.Step(falling, NoInput, Dt);

            Assert.IsFalse(s.Airborne);
            Assert.Greater(s.VX, 0.5f);
        }

        // ---------- determinizm ----------

        [Test]
        public void Step_IsIndependentOfStepSubdivision()
        {
            var p = new SineProfile(3f, 50f);
            var m = Boosted(p, Settings(drag: 0.05f, quadraticDrag: 0.002f));
            var start = Grounded(p, 0f, 15f);

            var coarse = start;
            for (int i = 0; i < 50; i++) coarse = m.Step(coarse, Right, 0.1f);
            var fine = start;
            for (int i = 0; i < 500; i++) fine = m.Step(fine, Right, 0.01f);

            Assert.AreEqual(fine.Z, coarse.Z, 0.05f);
            Assert.AreEqual(fine.X, coarse.X, 0.05f);
            Assert.AreEqual(fine.Y, coarse.Y, 0.05f);
            Assert.AreEqual(fine.Speed, coarse.Speed, 0.05f);
        }

        // ---------- ruch boczny z bezwładnością ----------

        static MotionSettings WideTrack()
        {
            var s = Settings();
            s.trackHalfWidth = 200f; // żeby krawędź toru nie zatrzymała ruchu bocznego w trakcie testu
            return s;
        }

        [Test]
        public void Step_SteerInput_AcceleratesUpToMaxLateralSpeed()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p, WideTrack());

            var early = Run(m, Grounded(p, 0f, 10f), Right, 0.1f);
            var late = Run(m, Grounded(p, 0f, 10f), Right, 2f);

            Assert.Greater(early.VX, 0f);
            Assert.Less(early.VX, 15f * 0.9f, "lateral speed must build up, not jump");
            Assert.AreEqual(15f, late.VX, 0.5f);
            Assert.LessOrEqual(late.VX, 15f + 1e-4f);
        }

        [Test]
        public void Step_Steering_IsFaster_AtHigherForwardSpeed()
        {
            var p = new LinearProfile(0f);
            var settings = WideTrack();
            settings.lateralReferenceSpeed = 20f;
            settings.lateralMaxMultiplier = 2.5f;
            var m = Physics(p, settings);

            var slow = Run(m, Grounded(p, 0f, 15f), Right, 2f);   // poniżej prędkości odniesienia → bez zmian
            var fast = Run(m, Grounded(p, 0f, 40f), Right, 2f);   // 2× prędkość odniesienia → 2× szybszy skręt
            var insane = Run(m, Grounded(p, 0f, 90f), Right, 2f); // ograniczone mnożnikiem maksymalnym

            Assert.AreEqual(15f, slow.VX, 0.5f);
            Assert.AreEqual(30f, fast.VX, 1f);
            Assert.AreEqual(15f * 2.5f, insane.VX, 1f);
        }

        [Test]
        public void Step_NoSteer_LateralSpeedDecaysSmoothly()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p, WideTrack());
            var s = Run(m, Grounded(p, 0f, 10f), Right, 2f);
            Assert.Greater(s.VX, 14f, "precondition: moving sideways at full speed");

            float previous = s.VX;
            for (int i = 0; i < 100; i++)
            {
                s = m.Step(s, NoInput, Dt);
                float change = previous - s.VX;
                Assert.GreaterOrEqual(change, -1e-4f, "no bounce back");
                Assert.LessOrEqual(change, 4f * 15f * Dt + 1e-3f, $"step {i}: lateral speed must not jump");
                previous = s.VX;
            }
            Assert.Less(Math.Abs(s.VX), 0.5f);
        }

        [Test]
        public void Step_LateralInput_ClampedToTrackWidth()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p);

            var right = Run(m, Grounded(p, 0f, 10f), Right, 10f);
            var left = Run(m, Grounded(p, 0f, 10f), new PlayerInput(-1f, false), 10f);

            Assert.AreEqual(12f, right.X, 1e-4f);
            Assert.AreEqual(-12f, left.X, 1e-4f);
            Assert.AreEqual(0f, right.VX, 1e-4f, "lateral speed stops at the edge");
        }

        [Test]
        public void Step_LateralInputAboveOne_IsClamped()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p);

            var normal = Run(m, Grounded(p, 0f, 10f), Right, 0.3f);
            var tooMuch = Run(m, Grounded(p, 0f, 10f), new PlayerInput(5f, false), 0.3f);

            Assert.AreEqual(normal.VX, tooMuch.VX, 1e-4f);
        }

        [Test]
        public void Step_InAir_SteeringIsWeaker()
        {
            var p = new LinearProfile(0f);
            var m = Physics(p);

            var ground = Run(m, Grounded(p, 0f, 10f), Right, 0.2f);
            var air = Run(m, new PlayerState(0f, 100f, 0f, 10f, 0f, true), Right, 0.2f);

            Assert.Greater(air.VX, 0f);
            Assert.Less(air.VX, ground.VX);
        }

        [Test]
        public void Step_OnDuneSide_DriftsDownhillSideways_Weakly()
        {
            var field = new TiltedField(0.4f, 0f); // teren wznosi się w +x → spycha w -x
            var m = new PlayerMotionModel(field, Settings(), new RealisticSlope());
            var s = new PlayerState(0f, 0f, 0f, 10f, 0f, false);

            s = Run(m, s, NoInput, 1f);

            Assert.Less(s.VX, -0.2f);
            Assert.Greater(s.VX, -5f, "stabilizers keep the drift weak");
            Assert.AreEqual(field.Height(s.X, s.Z), s.Y, 1e-4f);
        }

        // ---------- integracja z prawdziwym terenem ----------

        [Test]
        public void Simulation_OnRandomTracks_AlwaysReachesMountainWithoutInput()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var field = new DuneField(new DuneFieldSettings(), seed);
                var m = new PlayerMotionModel(field, new MotionSettings(),
                    new ContinuousSlopeBoost(new BoostSettings()));
                var s = m.CreateStartState(0f);

                float t = 0f;
                // limit czasu z długości trasy: nawet przy minimalnej prędkości trzeba dojechać
                float timeLimit = field.MountainStart / new MotionSettings().minForwardSpeed + 10f;
                while (s.Z < field.MountainStart && t < timeLimit)
                {
                    float previousZ = s.Z;
                    s = m.Step(s, NoInput, Dt);
                    Assert.Greater(s.Z, previousZ, $"seed={seed} t={t}");
                    t += Dt;
                }

                Assert.GreaterOrEqual(s.Z, field.MountainStart, $"seed={seed} stuck at z={s.Z}");
            }
        }
    }
}
