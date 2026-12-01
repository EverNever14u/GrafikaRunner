using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class BankedSurfaceTests
    {
        class SlopedField : ITerrainField
        {
            public float TrackHalfWidth => 36f;
            public float Height(float x, float z) => 0.1f * z + 0.01f * x;
            public TerrainSample Sample(float x, float z) => new TerrainSample(Height(x, z), 0.01f, 0.1f);
        }

        static BankSettings Banks() => new BankSettings
        {
            bankWidth = 25f,
            bankHeight = 8f,
            noiseAmplitude = 3f,
            noiseScale = 0.08f
        };

        static float Field(float x, float z) => 0.1f * z + 0.01f * x;

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new BankedSurface(null, Banks(), 1));
            Assert.Throws<ArgumentNullException>(() => new BankedSurface(new SlopedField(), null, 1));
        }

        [Test]
        public void Height_InsideTrack_EqualsFieldHeight()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            for (float x = -36f; x <= 36f; x += 4.5f)
            for (float z = 0f; z < 200f; z += 9f)
                Assert.AreEqual(Field(x, z), s.Height(x, z), 1e-5f, $"x={x} z={z}");
        }

        [Test]
        public void Height_OutsideTrack_IsNeverBelowField()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            for (float x = -90f; x <= 90f; x += 0.9f)
            for (float z = 0f; z < 200f; z += 3.1f)
                Assert.GreaterOrEqual(s.Height(x, z), Field(x, z) - 1e-5f, $"x={x} z={z}");
        }

        [Test]
        public void Height_FarOutsideTrack_RisesIntoBanks()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            Assert.GreaterOrEqual(s.Height(36f + 25f, 50f) - Field(61f, 50f), 8f - 1e-4f);
            Assert.GreaterOrEqual(s.Height(-70f, 50f) - Field(-70f, 50f), 8f - 1e-4f);
        }

        [Test]
        public void Height_IsContinuousAtTrackEdge()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            Assert.AreEqual(s.Height(36f, 40f), s.Height(36.01f, 40f), 1e-2f);
            Assert.AreEqual(s.Height(-36f, 40f), s.Height(-36.01f, 40f), 1e-2f);
        }

        [Test]
        public void Height_SameSeed_IsDeterministic()
        {
            var a = new BankedSurface(new SlopedField(), Banks(), 99);
            var b = new BankedSurface(new SlopedField(), Banks(), 99);

            for (float x = -80f; x <= 80f; x += 3.3f)
                Assert.AreEqual(a.Height(x, 77f), b.Height(x, 77f), 1e-6f);
        }

        [Test]
        public void IsOnTrack_ReflectsFieldHalfWidth()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 1);

            Assert.IsTrue(s.IsOnTrack(0f));
            Assert.IsTrue(s.IsOnTrack(-36f));
            Assert.IsFalse(s.IsOnTrack(36.5f));
        }
    }
}
