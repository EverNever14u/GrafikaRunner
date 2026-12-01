using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class DuneProfileTests
    {
        const int SeedCount = 50;

        static DuneSettings Settings() => new DuneSettings
        {
            trackLength = 1000f,
            startFlatLength = 30f,
            blendLength = 40f,
            mountainLength = 150f,
            peakHeight = 60f,
            waveCount = 3,
            minWavelength = 30f,
            maxWavelength = 80f,
            maxDuneSlope = 0.7f,
            minAmplitudeFactor = 0.5f
        };

        [Test]
        public void Height_SameSeed_ReturnsSameValues()
        {
            var a = new DuneProfile(Settings(), 123);
            var b = new DuneProfile(Settings(), 123);

            for (float z = 0f; z < 1000f; z += 7.3f)
                Assert.AreEqual(a.Height(z), b.Height(z), 1e-6f, $"z={z}");
        }

        [Test]
        public void Height_DifferentSeeds_ProduceDifferentTerrain()
        {
            var a = new DuneProfile(Settings(), 1);
            var b = new DuneProfile(Settings(), 2);

            float diff = 0f;
            for (float z = 100f; z < 800f; z += 5f)
                diff += Math.Abs(a.Height(z) - b.Height(z));

            Assert.Greater(diff, 1f);
        }

        [Test]
        public void Height_InStartZone_IsFlatAtZero()
        {
            var p = new DuneProfile(Settings(), 7);

            for (float z = -20f; z <= 30f; z += 2.5f)
            {
                Assert.AreEqual(0f, p.Height(z), 1e-5f, $"height z={z}");
                Assert.AreEqual(0f, p.Slope(z), 1e-5f, $"slope z={z}");
            }
        }

        [Test]
        public void Height_AtTrackEnd_EqualsPeakHeight()
        {
            var p = new DuneProfile(Settings(), 7);

            Assert.AreEqual(1000f, p.TrackEnd, 1e-5f);
            Assert.AreEqual(850f, p.MountainStart, 1e-5f);
            Assert.AreEqual(60f, p.Height(p.TrackEnd), 1e-4f);
        }

        [Test]
        public void Height_BeyondTrackEnd_StaysAtPeak()
        {
            var p = new DuneProfile(Settings(), 7);

            Assert.AreEqual(60f, p.Height(1001f), 1e-4f);
            Assert.AreEqual(60f, p.Height(1500f), 1e-4f);
        }

        [Test]
        public void Mountain_RisesMonotonicallyToPeak()
        {
            var p = new DuneProfile(Settings(), 7);

            float previous = p.Height(p.MountainStart);
            for (float z = p.MountainStart + 1f; z <= p.TrackEnd; z += 1f)
            {
                float h = p.Height(z);
                Assert.GreaterOrEqual(h, previous, $"z={z}");
                previous = h;
            }
        }

        [Test]
        public void Mountain_EndsWithUpwardLaunchSlope()
        {
            var p = new DuneProfile(Settings(), 7);

            Assert.Greater(p.Slope(p.TrackEnd - 0.01f), 0.5f);
        }

        [Test]
        public void Slope_MatchesNumericalDerivative()
        {
            const float h = 0.01f;
            for (int seed = 0; seed < 10; seed++)
            {
                var p = new DuneProfile(Settings(), seed);
                for (float z = 1f; z < 999f; z += 13.7f)
                {
                    float numeric = (p.Height(z + h) - p.Height(z - h)) / (2f * h);
                    Assert.AreEqual(numeric, p.Slope(z), 1e-2f, $"seed={seed} z={z}");
                }
            }
        }

        [Test]
        public void SecondDerivative_MatchesNumericalDerivativeOfSlope()
        {
            const float h = 0.01f;
            for (int seed = 0; seed < 10; seed++)
            {
                var p = new DuneProfile(Settings(), seed);
                for (float z = 1f; z < 999f; z += 13.7f)
                {
                    float numeric = (p.Slope(z + h) - p.Slope(z - h)) / (2f * h);
                    Assert.AreEqual(numeric, p.SecondDerivative(z), 1e-2f, $"seed={seed} z={z}");
                }
            }
        }

        [Test]
        public void Slope_InDuneZone_NeverExceedsMaxDuneSlope_ForAnySeed()
        {
            var s = Settings();
            for (int seed = 0; seed < SeedCount; seed++)
            {
                var p = new DuneProfile(s, seed);
                for (float z = 0f; z <= p.MountainStart; z += 0.5f)
                    Assert.LessOrEqual(Math.Abs(p.Slope(z)), s.maxDuneSlope + 1e-4f, $"seed={seed} z={z}");
            }
        }

        [Test]
        public void Dunes_HaveNoticeableRelief_ForAnySeed()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                var p = new DuneProfile(Settings(), seed);
                float min = float.MaxValue, max = float.MinValue;
                for (float z = 100f; z <= 800f; z += 1f)
                {
                    float hgt = p.Height(z);
                    min = Math.Min(min, hgt);
                    max = Math.Max(max, hgt);
                }
                Assert.Greater(max - min, 4f, $"seed={seed}");
            }
        }

        [Test]
        public void Constructor_TrackTooShortForZones_Throws()
        {
            var s = Settings();
            s.trackLength = 200f; // 30 + 2*40 + 150 > 200

            Assert.Throws<ArgumentException>(() => new DuneProfile(s, 1));
        }

        [Test]
        public void Constructor_NullSettings_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DuneProfile(null, 1));
        }
    }
}
