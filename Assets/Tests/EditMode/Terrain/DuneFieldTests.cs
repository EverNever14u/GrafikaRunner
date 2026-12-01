using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class DuneFieldTests
    {
        static readonly DuneFieldSettings S = new DuneFieldSettings();

        [Test]
        public void Constructor_NullSettings_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DuneField(null, 1));
        }

        [Test]
        public void Properties_ReflectSettings()
        {
            var f = new DuneField(S, 1);

            Assert.AreEqual(S.trackLength, f.TrackEnd, 1e-5f);
            Assert.AreEqual(S.trackLength - S.mountainLength, f.MountainStart, 1e-5f);
            Assert.AreEqual(S.trackHalfWidth, f.TrackHalfWidth, 1e-5f);
            Assert.AreEqual(1, f.Seed);
            Assert.Greater(f.Features.Count, 0);
        }

        [Test]
        public void SameSeed_IsDeterministic()
        {
            var a = new DuneField(S, 9);
            var b = new DuneField(S, 9);

            for (float z = 0f; z < 1000f; z += 11.3f)
            for (float x = -36f; x <= 36f; x += 9f)
                Assert.AreEqual(a.Height(x, z), b.Height(x, z), 1e-6f);
        }

        [Test]
        public void StartZone_IsFlatAtZero()
        {
            var f = new DuneField(S, 4);

            for (float z = -20f; z <= S.startFlatLength; z += 2.5f)
            for (float x = -36f; x <= 36f; x += 6f)
            {
                var s = f.Sample(x, z);
                Assert.AreEqual(0f, s.Height, 1e-5f, $"({x},{z})");
                Assert.AreEqual(0f, s.DhDx, 1e-5f, $"({x},{z})");
                Assert.AreEqual(0f, s.DhDz, 1e-5f, $"({x},{z})");
            }
        }

        [Test]
        public void Mountain_SpansWholeWidth_RisesToPeak_AndEndsWithLaunchSlope()
        {
            var f = new DuneField(S, 4);

            foreach (float x in new[] { -30f, 0f, 30f })
            {
                float previous = f.Height(x, f.MountainStart);
                for (float z = f.MountainStart + 1f; z <= f.TrackEnd; z += 1f)
                {
                    float h = f.Height(x, z);
                    Assert.GreaterOrEqual(h, previous - 1e-4f, $"x={x} z={z}");
                    previous = h;
                }
                Assert.AreEqual(S.peakHeight, f.Height(x, f.TrackEnd), 1e-3f);
                Assert.AreEqual(S.peakHeight, f.Height(x, f.TrackEnd + 200f), 1e-3f);
                Assert.Greater(f.Sample(x, f.TrackEnd - 0.01f).DhDz, 0.5f);
            }
        }

        [Test]
        public void Gradient_MatchesNumericalDerivative_ForManySeeds()
        {
            const float h = 0.01f;
            for (int seed = 0; seed < 8; seed++)
            {
                var f = new DuneField(S, seed);
                var rng = new Random(seed);
                for (int i = 0; i < 200; i++)
                {
                    float x = (float)(rng.NextDouble() * 72 - 36);
                    float z = (float)(rng.NextDouble() * (S.trackLength - 2));
                    var s = f.Sample(x, z);
                    float nx = (f.Height(x + h, z) - f.Height(x - h, z)) / (2f * h);
                    float nz = (f.Height(x, z + h) - f.Height(x, z - h)) / (2f * h);
                    Assert.AreEqual(nx, s.DhDx, 2e-2f, $"seed={seed} dh/dx ({x},{z})");
                    Assert.AreEqual(nz, s.DhDz, 2e-2f, $"seed={seed} dh/dz ({x},{z})");
                }
            }
        }

        [Test]
        public void SpatialIndex_GivesSameResultAsBruteForce()
        {
            var f = new DuneField(S, 21);
            var rng = new Random(1);
            for (int i = 0; i < 2000; i++)
            {
                float x = (float)(rng.NextDouble() * 200 - 100);
                float z = (float)(rng.NextDouble() * 1100 - 50);
                Assert.AreEqual(f.SampleBruteForce(x, z).Height, f.Sample(x, z).Height, 1e-5f, $"({x},{z})");
            }
        }

        [Test]
        public void Terrain_IsIrregularAcrossTrack_ForEverySeed()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var f = new DuneField(S, seed);
                float maxDifference = 0f;
                for (float z = S.startFlatLength; z < f.MountainStart; z += 2f)
                    maxDifference = Math.Max(maxDifference, Math.Abs(f.Height(-20f, z) - f.Height(20f, z)));

                Assert.Greater(maxDifference, 2f, $"seed={seed}");
            }
        }

        [Test]
        public void Field_UsesProvidedFeatures()
        {
            var dune = DuneFeature.Single(0f, 300f, 10f, 5f, 20f, 8f, 0f);
            var f = new DuneField(S, 1, new[] { dune });

            Assert.AreEqual(1, f.Features.Count);
            Assert.AreEqual(5f, f.Height(0f, 300f) - f.BaseHeight(0f, 300f), 1e-4f);
        }
    }
}
