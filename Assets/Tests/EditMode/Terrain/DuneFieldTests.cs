using System;
using System.Linq;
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
                Assert.Greater(f.Sample(x, f.TrackEnd - 0.01f).DhDz, 0.5f);
            }
        }

        [Test]
        public void BeyondThePeak_TheMountainFallsBackToTheDesert()
        {
            // za szczytem nie ma płaskowyżu — góra opada do poziomu pustyni (tam stoją wydmy w tle)
            var f = new DuneField(S, 4);
            foreach (float x in new[] { -30f, 0f, 30f })
            {
                float previous = f.Height(x, f.TrackEnd);
                for (float z = f.TrackEnd + 1f; z <= f.TrackEnd + S.mountainBackLength; z += 1f)
                {
                    float h = f.Height(x, z);
                    Assert.LessOrEqual(h, previous + 1e-4f, $"x={x} z={z}: only down");
                    previous = h;
                }
                Assert.Less(f.Height(x, f.TrackEnd + S.mountainBackLength + 50f), 0.15f * S.peakHeight);
                Assert.AreEqual(f.Height(x, f.TrackEnd), f.Height(x, f.TrackEnd + 0.05f), 0.05f, "no step at the peak");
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
                    // dzielimy przez faktycznie reprezentowany krok: przy z ~ 5000 float ma rozdzielczość ~0.0005,
                    // więc z ± h nie jest dokładnie odległe o 2h
                    float xp = x + h, xm = x - h, zp = z + h, zm = z - h;
                    float nx = (f.Height(xp, z) - f.Height(xm, z)) / (xp - xm);
                    float nz = (f.Height(x, zp) - f.Height(x, zm)) / (zp - zm);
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
            var dune = DuneFeature.Single(0f, 300f, 10f, 5f, 20f, 8f, 0f, 0f, 10f, 1);
            var f = new DuneField(S, 1, new[] { dune });

            Assert.AreEqual(1, f.Features.Count);
            Assert.AreEqual(5f, f.Height(0f, 300f) - f.BaseHeight(0f, 300f), 1e-4f);
        }

        [Test]
        public void FlatSections_AreUneven()
        {
            // teren bez wydm (tylko szum) między startem a górą nie jest idealnie płaski
            var f = new DuneField(S, 3, new DuneFeature[0]);
            double sum = 0, sumSq = 0; int n = 0;
            for (float z = 100f; z < 800f; z += 3f)
            for (float x = -30f; x <= 30f; x += 5f)
            {
                double h = f.Height(x, z);
                sum += h; sumSq += h * h; n++;
            }
            double std = Math.Sqrt(sumSq / n - (sum / n) * (sum / n));

            Assert.Greater(std, 0.2);
        }

        [Test]
        public void Validate_InvalidSettings_ThrowWithMessage()
        {
            var tooShort = new DuneFieldSettings { trackLength = 200f };
            var noWidth = new DuneFieldSettings { trackHalfWidth = 0f };
            var badRange = new DuneFieldSettings { singleHalfWidthMin = 20f, singleHalfWidthMax = 10f };
            var singleWiderThanTrack = new DuneFieldSettings { trackHalfWidth = 10f };

            Assert.Throws<ArgumentException>(() => new DuneField(tooShort, 1));
            Assert.Throws<ArgumentException>(() => new DuneField(noWidth, 1));
            Assert.Throws<ArgumentException>(() => new DuneField(badRange, 1));
            Assert.Throws<ArgumentException>(() => new DuneField(singleWiderThanTrack, 1));
            Assert.DoesNotThrow(() => new DuneFieldSettings().Validate());
        }

        [Test]
        public void TrackLength_IsTheOnlySettingNeededToChangeGameLength()
        {
            foreach (float length in new[] { 1000f, 5000f, 12000f })
            {
                var s = new DuneFieldSettings { trackLength = length };
                var f = new DuneField(s, 3);

                Assert.AreEqual(length, f.TrackEnd, 1e-3f);
                Assert.AreEqual(length - s.mountainLength, f.MountainStart, 1e-3f, "mountain moves to the end");
                Assert.AreEqual(s.peakHeight, f.Height(0f, length), 1e-3f);

                // wydmy wypełniają całą trasę — ostatni grzbiet blisko strefy przed górą
                float lastRidge = f.Features.Where(d => d.Kind == DuneKind.Ridge).Max(d => d.MaxZ);
                Assert.Greater(lastRidge, s.DuneZoneEnd - (s.ridgeGapMax + s.ridgeWindwardMax + s.ridgeSlipMax + 2 * s.ridgeCurveMax),
                    $"length={length}");
            }
        }

        [Test]
        public void DefaultGame_IsLong()
        {
            Assert.AreEqual(10000f, new DuneFieldSettings().trackLength, 1e-3f, "Etap 10a: ~3 min run");
        }

        [Test]
        public void WideTrack_GeneratesWithinTimeBudget()
        {
            var wide = new DuneFieldSettings { trackHalfWidth = 360f };
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var f = new DuneField(wide, 1);
            long generateMs = watch.ElapsedMilliseconds;

            watch.Restart();
            for (float z = 0f; z < 50f; z += 2f)
            for (float x = -25f; x < 25f; x += 2f)
                f.Sample(x + 100f, z + 300f);
            long sampleMs = watch.ElapsedMilliseconds;

            Assert.Less(generateMs, 3000, "field generation");
            Assert.Less(sampleMs, 100, "sampling one 50x50 m chunk");
            Assert.Greater(f.Features.Count, 50);
        }
    }
}
