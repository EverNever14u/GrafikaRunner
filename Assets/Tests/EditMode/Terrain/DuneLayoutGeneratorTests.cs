using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class DuneLayoutGeneratorTests
    {
        const int SeedCount = 40;
        static readonly DuneFieldSettings S = new DuneFieldSettings();

        static IReadOnlyList<DuneFeature> Layout(int seed) => new DuneLayoutGenerator(S, seed).Generate();

        static IEnumerable<IReadOnlyList<DuneFeature>> ManyLayouts()
        {
            for (int seed = 0; seed < SeedCount; seed++) yield return Layout(seed);
        }

        static DuneFieldSettings Wide(float factor)
        {
            var s = new DuneFieldSettings();
            s.trackHalfWidth *= factor;
            return s;
        }

        static void AssertPassableGap(IReadOnlyList<DuneFeature> layout, DuneFieldSettings s)
        {
            var singles = layout.Where(f => f.Kind == DuneKind.Single).ToList();
            for (float z = 0f; z < s.trackLength; z += 1f)
            {
                var intervals = singles.Where(f => f.MinZ <= z && z <= f.MaxZ)
                    .Select(f => (f.MinX, f.MaxX)).ToList();
                float gap = DuneLayoutGenerator.MaxFreeGap(intervals, -s.trackHalfWidth, s.trackHalfWidth);
                Assert.GreaterOrEqual(gap, s.minPassGap - 1e-4f, $"z={z}");
            }
        }

        [Test]
        public void SameSeed_SameLayout()
        {
            var a = Layout(5);
            var b = Layout(5);

            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].MinX, b[i].MinX, 1e-6f);
                Assert.AreEqual(a[i].MinZ, b[i].MinZ, 1e-6f);
                Assert.AreEqual(a[i].Height, b[i].Height, 1e-6f);
            }
        }

        [Test]
        public void DifferentSeeds_DifferentLayouts()
        {
            var a = Layout(1);
            var b = Layout(2);

            bool differs = a.Count != b.Count || a.Zip(b, (p, q) => Math.Abs(p.MinZ - q.MinZ) > 0.01f).Any(d => d);
            Assert.IsTrue(differs);
        }

        [Test]
        public void EveryLayout_HasRidges_AndAtLeastMinimumSingles()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                var generator = new DuneLayoutGenerator(S, seed);
                var l = generator.Generate();

                Assert.GreaterOrEqual(l.Count(f => f.Kind == DuneKind.Ridge), 3, $"seed={seed}");
                Assert.GreaterOrEqual(generator.MinimumSingleCount, 4, $"seed={seed}");
                Assert.GreaterOrEqual(l.Count(f => f.Kind == DuneKind.Single), generator.MinimumSingleCount, $"seed={seed}");
            }
        }

        [Test]
        public void NoDunesInStartZone()
        {
            foreach (var l in ManyLayouts())
                foreach (var f in l)
                    Assert.GreaterOrEqual(f.MinZ, S.startFlatLength - 1e-4f);
        }

        [Test]
        public void NoDunesNearMountain()
        {
            float limit = S.trackLength - S.mountainLength - S.mountainClearance;
            foreach (var l in ManyLayouts())
                foreach (var f in l)
                    Assert.LessOrEqual(f.MaxZ, limit + 1e-4f);
        }

        [Test]
        public void Ridges_CoverWholeTrackWidth()
        {
            foreach (var l in ManyLayouts())
                foreach (var f in l.Where(f => f.Kind == DuneKind.Ridge))
                {
                    Assert.LessOrEqual(f.FullHeightMinX, -S.trackHalfWidth);
                    Assert.GreaterOrEqual(f.FullHeightMaxX, S.trackHalfWidth);
                }
        }

        [Test]
        public void Ridges_AppearRegularlyAlongTrack()
        {
            // odległość grzbietów = zjazd poprzedniej + wolna przerwa + podjazd następnej (+ wygięcia grzbietów)
            float maxGap = S.ridgeGapMax + S.ridgeWindwardMax + S.ridgeSlipMax + 2 * S.ridgeCurveMax;
            foreach (var l in ManyLayouts())
            {
                var crests = l.Where(f => f.Kind == DuneKind.Ridge).Select(f => f.CrestZ).OrderBy(z => z).ToList();
                for (int i = 1; i < crests.Count; i++)
                    Assert.LessOrEqual(crests[i] - crests[i - 1], maxGap);
            }
        }

        [Test]
        public void SingleDunes_LieInsideTrack()
        {
            foreach (var l in ManyLayouts())
                foreach (var f in l.Where(f => f.Kind == DuneKind.Single))
                {
                    Assert.GreaterOrEqual(f.MinX, -S.trackHalfWidth - 1e-4f);
                    Assert.LessOrEqual(f.MaxX, S.trackHalfWidth + 1e-4f);
                }
        }

        [Test]
        public void Footprints_DoNotOverlap()
        {
            float g = S.footprintGap - 1e-3f;
            foreach (var l in ManyLayouts())
                for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    var a = l[i]; var b = l[j];
                    bool overlap = a.MinX - g < b.MaxX && b.MinX - g < a.MaxX &&
                                   a.MinZ - g < b.MaxZ && b.MinZ - g < a.MaxZ;
                    Assert.IsFalse(overlap, $"features {i} and {j} overlap");
                }
        }

        [Test]
        public void SingleDunes_AlwaysLeavePassableGap()
        {
            foreach (var l in ManyLayouts()) AssertPassableGap(l, S);
        }

        [Test]
        public void WindwardSlopes_NeverExceedLimit()
        {
            foreach (var l in ManyLayouts())
                foreach (var f in l)
                    Assert.LessOrEqual(f.MaxWindwardSlope, S.maxWindwardSlope + 1e-4f);
        }

        [Test]
        public void Ridges_AreIrregular()
        {
            foreach (var l in ManyLayouts())
                foreach (var f in l.Where(f => f.Kind == DuneKind.Ridge))
                {
                    Assert.Greater(f.HeightVariation, 0f);
                    Assert.Greater(f.CurveAmplitude, 0f);
                }
        }

        // ---------- skalowalność ----------

        [Test]
        public void Layout_ScalesWithTrackWidth()
        {
            var wide = Wide(10f);
            double normal = 0, scaled = 0;
            for (int seed = 0; seed < 10; seed++)
            {
                normal += Layout(seed).Count(f => f.Kind == DuneKind.Single);
                scaled += new DuneLayoutGenerator(wide, seed).Generate().Count(f => f.Kind == DuneKind.Single);
            }

            double ratio = scaled / normal;
            Assert.That(ratio, Is.InRange(6.0, 14.0), $"ratio={ratio}");
        }

        [Test]
        public void WideTrack_KeepsAllRules()
        {
            var wide = Wide(10f);
            for (int seed = 0; seed < 3; seed++)
            {
                var l = new DuneLayoutGenerator(wide, seed).Generate();
                AssertPassableGap(l, wide);
                foreach (var f in l.Where(f => f.Kind == DuneKind.Ridge))
                {
                    Assert.LessOrEqual(f.FullHeightMinX, -wide.trackHalfWidth);
                    Assert.GreaterOrEqual(f.FullHeightMaxX, wide.trackHalfWidth);
                }
                foreach (var f in l.Where(f => f.Kind == DuneKind.Single))
                {
                    Assert.GreaterOrEqual(f.MinX, -wide.trackHalfWidth - 1e-4f);
                    Assert.LessOrEqual(f.MaxX, wide.trackHalfWidth + 1e-4f);
                }
            }
        }

        [Test]
        public void MaxFreeGap_ComputesLargestHole()
        {
            var intervals = new List<(float, float)> { (-10f, -2f), (3f, 6f) };

            Assert.AreEqual(14f, DuneLayoutGenerator.MaxFreeGap(intervals, -20f, 20f), 1e-5f);
            Assert.AreEqual(40f, DuneLayoutGenerator.MaxFreeGap(new List<(float, float)>(), -20f, 20f), 1e-5f);
        }

        // ---------- tempo trasy (Etap 10a): odstępy w czasie reakcji ----------

        static TrackPace Pace(DuneFieldSettings s) => new TrackPace(30f, 75f, s.trackLength);

        [Test]
        public void Ridges_FreeGapGrowsWithSpeed_SameReactionTime()
        {
            var pace = Pace(S);
            bool sawWideGap = false;
            for (int seed = 0; seed < SeedCount; seed++)
            {
                var ridges = new DuneLayoutGenerator(S, seed, pace).Generate()
                    .Where(f => f.Kind == DuneKind.Ridge).OrderBy(f => f.CrestZ).ToList();
                for (int i = 1; i < ridges.Count; i++)
                {
                    float from = ridges[i - 1].MaxZ, gap = ridges[i].MinZ - from;
                    float scale = pace.Scale(from);
                    Assert.GreaterOrEqual(gap, S.ridgeGapMin * scale - 0.05f, $"seed {seed}, z={from}: gap shorter than the reaction time");
                    Assert.LessOrEqual(gap, S.ridgeGapMax * scale + 0.05f, $"seed {seed}, z={from}");
                    if (gap > S.ridgeGapMax + 1f) sawWideGap = true;
                }
            }
            Assert.IsTrue(sawWideGap, "far along the track gaps are wider than at the start");
        }

        [Test]
        public void SingleDunes_GetSparser_WhereTheShipIsFaster()
        {
            // prawie bez grzbietów — żeby porównywać tę samą wolną powierzchnię na początku i na końcu
            var s = new DuneFieldSettings { ridgeGapMin = 4000f, ridgeGapMax = 4000f };
            var pace = Pace(s);
            float mid = 0.5f * (s.startFlatLength + s.DuneZoneEnd);
            int early = 0, late = 0;
            for (int seed = 0; seed < SeedCount; seed++)
                foreach (var f in new DuneLayoutGenerator(s, seed, pace).Generate().Where(f => f.Kind == DuneKind.Single))
                    if (f.CrestZ < mid) early++; else late++;
            // średnie tempo: pierwsza połowa ×1.375, druga ×2.125 → na metr ok. 0.65 tylu wydm
            Assert.Less(late, early * 0.8f, "fewer small dunes per metre at high speed — same number per second");
        }

        [Test]
        public void PacedLayout_KeepsAllRules()
        {
            var pace = Pace(S);
            for (int seed = 0; seed < 10; seed++)
            {
                var layout = new DuneLayoutGenerator(S, seed, pace).Generate();
                Assert.IsTrue(layout.Any(f => f.Kind == DuneKind.Ridge));
                AssertPassableGap(layout, S);
            }
        }
    }
}
