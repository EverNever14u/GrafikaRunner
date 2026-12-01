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
