using NUnit.Framework;
using ToTheStars.Core.Player;

namespace ToTheStars.Tests.EditMode.Player
{
    public class BoostModelTests
    {
        const float G = 20f;

        static BoostContext Ground(float sinSlope) => new BoostContext(sinSlope, speed: 20f, gravity: G,
            input: new PlayerInput(0f, false), airborne: false);

        static BoostContext Air(float sinSlope) => new BoostContext(sinSlope, speed: 20f, gravity: G,
            input: new PlayerInput(0f, false), airborne: true);

        static ContinuousSlopeBoost Boost() => new ContinuousSlopeBoost(new BoostSettings
        {
            uphillBoost = 1.4f,
            downhillFactor = 0.6f
        });

        [Test]
        public void Continuous_Uphill_GivesPositiveAcceleration()
        {
            Assert.AreEqual(1.4f * G * 0.5f, Boost().Acceleration(Ground(0.5f), 0.02f), 1e-4f);
        }

        [Test]
        public void Continuous_Downhill_AcceleratesLessThanUphill()
        {
            var boost = Boost();
            float down = boost.Acceleration(Ground(-0.5f), 0.02f);
            float up = boost.Acceleration(Ground(0.5f), 0.02f);

            Assert.Greater(down, 0f);
            Assert.Less(down, up);
            Assert.AreEqual(0.6f * G * 0.5f, down, 1e-4f);
        }

        [Test]
        public void Continuous_Flat_NoAcceleration()
        {
            Assert.AreEqual(0f, Boost().Acceleration(Ground(0f), 0.02f), 1e-6f);
        }

        [Test]
        public void Continuous_InAir_NoAcceleration()
        {
            Assert.AreEqual(0f, Boost().Acceleration(Air(0.5f), 0.02f), 1e-6f);
        }

        // ---------- prędkość rosnąca z postępem gry ----------

        static ProgressiveSpeed Progressive() => new ProgressiveSpeed(new ProgressionSettings
        {
            speedAtStart = 25f,
            speedAtEnd = 75f,
            responsiveness = 1.5f,
            uphillSlowdown = 0.25f,
            downhillPush = 0.25f
        }, trackLength: 5000f);

        static BoostContext At(float z, float speed, float sinSlope = 0f, float drag = 0f, bool airborne = false) =>
            new BoostContext(sinSlope, speed, G, new PlayerInput(0f), airborne, z, drag);

        [Test]
        public void Progressive_TargetSpeed_GrowsWithProgress()
        {
            var p = Progressive();

            Assert.AreEqual(25f, p.TargetSpeed(0f), 1e-4f);
            Assert.AreEqual(50f, p.TargetSpeed(2500f), 1e-4f);
            Assert.AreEqual(75f, p.TargetSpeed(5000f), 1e-4f);
            Assert.AreEqual(75f, p.TargetSpeed(9000f), 1e-4f, "clamped after the end");
        }

        [Test]
        public void Progressive_AcceleratesBelowTarget_SlowsAboveTarget()
        {
            var p = Progressive();

            Assert.Greater(p.Acceleration(At(0f, 10f), 0.02f), 0f);
            Assert.Less(p.Acceleration(At(0f, 40f), 0.02f), 0f);
            Assert.AreEqual(0f, p.Acceleration(At(0f, 25f), 0.02f), 1e-4f);
        }

        [Test]
        public void Progressive_CompensatesDrag_AtTargetSpeed()
        {
            // model ruchu odejmuje opór — strategia go wyrównuje, żeby na płaskim dało się utrzymać prędkość docelową
            Assert.AreEqual(3f, Progressive().Acceleration(At(0f, 25f, drag: 3f), 0.02f), 1e-4f);
        }

        [Test]
        public void Progressive_HillsOnlySlowSlightly_DownhillsPushSlightly()
        {
            var p = Progressive();
            float flat = p.Acceleration(At(0f, 25f), 0.02f);
            float up = p.Acceleration(At(0f, 25f, sinSlope: 0.5f), 0.02f);
            float down = p.Acceleration(At(0f, 25f, sinSlope: -0.5f), 0.02f);

            Assert.Less(up, flat);
            Assert.Greater(up, -0.3f * G * 0.5f, "uphill is much gentler than real gravity");
            Assert.Greater(down, flat);
        }

        [Test]
        public void Progressive_InAir_NoAcceleration()
        {
            Assert.AreEqual(0f, Progressive().Acceleration(At(0f, 10f, airborne: true), 0.02f), 1e-6f);
        }

        [Test]
        public void Factory_DefaultType_IsProgressive()
        {
            Assert.AreEqual(BoostType.Progressive, BoostFactory.DefaultType);
            Assert.IsInstanceOf<ProgressiveSpeed>(BoostFactory.Create(BoostType.Progressive, new BoostSettings(), new ProgressionSettings(), 5000f));
            Assert.IsInstanceOf<ContinuousSlopeBoost>(BoostFactory.Create(BoostType.Continuous, new BoostSettings(), new ProgressionSettings(), 5000f));
        }

        [Test]
        public void Realistic_Uphill_Decelerates_DownhillAccelerates()
        {
            var realistic = new RealisticSlope();

            Assert.AreEqual(-G * 0.5f, realistic.Acceleration(Ground(0.5f), 0.02f), 1e-4f);
            Assert.AreEqual(G * 0.5f, realistic.Acceleration(Ground(-0.5f), 0.02f), 1e-4f);
            Assert.AreEqual(0f, realistic.Acceleration(Air(0.5f), 0.02f), 1e-6f);
        }
    }
}
