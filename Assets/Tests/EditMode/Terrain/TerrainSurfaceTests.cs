using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class TerrainSurfaceTests
    {
        class FakeProfile : IHeightProfile
        {
            public float Height(float z) => 0.1f * z;
            public float Slope(float z) => 0.1f;
            public float SecondDerivative(float z) => 0f;
        }

        static BankSettings Banks() => new BankSettings
        {
            trackHalfWidth = 12f,
            bankWidth = 25f,
            bankHeight = 8f,
            noiseAmplitude = 3f,
            noiseScale = 0.08f
        };

        [Test]
        public void Height_InsideTrack_EqualsProfileHeight()
        {
            var s = new TerrainSurface(new FakeProfile(), Banks(), 5);

            for (float x = -12f; x <= 12f; x += 1.5f)
            for (float z = 0f; z < 200f; z += 9f)
                Assert.AreEqual(0.1f * z, s.Height(x, z), 1e-5f, $"x={x} z={z}");
        }

        [Test]
        public void Height_OutsideTrack_IsNeverBelowProfile()
        {
            var s = new TerrainSurface(new FakeProfile(), Banks(), 5);

            for (float x = -60f; x <= 60f; x += 0.7f)
            for (float z = 0f; z < 200f; z += 3.1f)
                Assert.GreaterOrEqual(s.Height(x, z), 0.1f * z - 1e-5f, $"x={x} z={z}");
        }

        [Test]
        public void Height_FarOutsideTrack_RisesIntoBanks()
        {
            var s = new TerrainSurface(new FakeProfile(), Banks(), 5);

            // przy z=50 profil ma wysokość 5; na pełnej szerokości skarpy dochodzi co najmniej bankHeight
            Assert.GreaterOrEqual(s.Height(12f + 25f, 50f) - 5f, 8f - 1e-4f);
            Assert.GreaterOrEqual(s.Height(-40f, 50f) - 5f, 8f - 1e-4f);
        }

        [Test]
        public void Height_IsContinuousAtTrackEdge()
        {
            var s = new TerrainSurface(new FakeProfile(), Banks(), 5);

            Assert.AreEqual(s.Height(12f, 40f), s.Height(12.01f, 40f), 1e-2f);
            Assert.AreEqual(s.Height(-12f, 40f), s.Height(-12.01f, 40f), 1e-2f);
        }

        [Test]
        public void Height_SameSeed_IsDeterministic()
        {
            var a = new TerrainSurface(new FakeProfile(), Banks(), 99);
            var b = new TerrainSurface(new FakeProfile(), Banks(), 99);

            for (float x = -50f; x <= 50f; x += 3.3f)
                Assert.AreEqual(a.Height(x, 77f), b.Height(x, 77f), 1e-6f);
        }

        [Test]
        public void IsOnTrack_ReflectsHalfWidth()
        {
            var s = new TerrainSurface(new FakeProfile(), Banks(), 1);

            Assert.IsTrue(s.IsOnTrack(0f));
            Assert.IsTrue(s.IsOnTrack(-12f));
            Assert.IsFalse(s.IsOnTrack(12.5f));
        }
    }
}
