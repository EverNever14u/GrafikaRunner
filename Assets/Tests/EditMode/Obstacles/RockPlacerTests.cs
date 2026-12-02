using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class RockPlacerTests
    {
        const int SeedCount = 30;
        static readonly ObstacleSettings S = new ObstacleSettings();
        static readonly DuneFieldSettings T = new DuneFieldSettings();

        static IReadOnlyList<RockSpec> Rocks(int seed, DuneFieldSettings terrain = null)
        {
            terrain ??= T;
            var field = new DuneField(terrain, seed);
            return new RockPlacer(S, field, S.startClearance, terrain.DuneZoneEnd, seed).Generate();
        }

        static IEnumerable<(int seed, IReadOnlyList<RockSpec> rocks)> Many()
        {
            for (int seed = 0; seed < SeedCount; seed++) yield return (seed, Rocks(seed));
        }

        [Test]
        public void SameSeed_SameRocks_DifferentSeed_DifferentRocks()
        {
            var a = Rocks(3); var b = Rocks(3); var c = Rocks(4);

            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].X, b[i].X, 1e-6f);
                Assert.AreEqual(a[i].Z, b[i].Z, 1e-6f);
            }
            Assert.IsTrue(a.Count != c.Count || a.Zip(c, (p, q) => Math.Abs(p.Z - q.Z) > 0.01f).Any(d => d));
        }

        [Test]
        public void EveryTrack_HasRocks()
        {
            foreach (var (seed, rocks) in Many()) Assert.GreaterOrEqual(rocks.Count, 8, $"seed={seed}");
        }

        [Test]
        public void NoRocksNearStart_OrOnMountain()
        {
            foreach (var (seed, rocks) in Many())
                foreach (var r in rocks)
                {
                    Assert.GreaterOrEqual(r.Z - r.RadiusZ, S.startClearance - 1e-4f, $"seed={seed}");
                    Assert.LessOrEqual(r.Z + r.RadiusZ, T.DuneZoneEnd + 1e-4f, $"seed={seed}");
                }
        }

        [Test]
        public void RocksLieInsideTrack()
        {
            foreach (var (seed, rocks) in Many())
                foreach (var r in rocks)
                    Assert.LessOrEqual(Math.Abs(r.X) + r.Radius, T.trackHalfWidth + 1e-4f, $"seed={seed}");
        }

        [Test]
        public void RocksDoNotOverlap_AndKeepSpacing()
        {
            foreach (var (seed, rocks) in Many())
                for (int i = 0; i < rocks.Count; i++)
                for (int j = i + 1; j < rocks.Count; j++)
                {
                    float dx = rocks[i].X - rocks[j].X, dz = rocks[i].Z - rocks[j].Z;
                    float distance = (float)Math.Sqrt(dx * dx + dz * dz);
                    Assert.GreaterOrEqual(distance, rocks[i].Radius + rocks[j].Radius + S.minSpacing - 1e-3f, $"seed={seed}");
                }
        }

        [Test]
        public void Rocks_AlwaysLeavePassableGap()
        {
            foreach (var (seed, rocks) in Many())
                for (float z = 0f; z < T.trackLength; z += 0.5f)
                {
                    var intervals = rocks.Where(r => Math.Abs(r.Z - z) <= r.RadiusZ)
                        .Select(r => (r.X - r.Radius, r.X + r.Radius)).ToList();
                    float gap = DuneLayoutGenerator.MaxFreeGap(intervals, -T.trackHalfWidth, T.trackHalfWidth);
                    Assert.GreaterOrEqual(gap, S.minPassGap - 1e-3f, $"seed={seed} z={z}");
                }
        }

        [Test]
        public void Rocks_StandOnGentleGround_WithCorrectBaseHeight()
        {
            foreach (var (seed, _) in Many().Take(10))
            {
                var field = new DuneField(T, seed);
                foreach (var r in new RockPlacer(S, field, S.startClearance, T.DuneZoneEnd, seed).Generate())
                {
                    var g = field.Sample(r.X, r.Z);
                    Assert.LessOrEqual(Math.Sqrt(g.DhDx * g.DhDx + g.DhDz * g.DhDz), S.maxPlacementSlope + 1e-4f);
                    Assert.AreEqual(g.Height, r.BaseY, 1e-4f);
                }
            }
        }

        [Test]
        public void RockSizes_AreWithinSettings()
        {
            foreach (var (_, rocks) in Many())
                foreach (var r in rocks)
                {
                    Assert.That(r.Radius, Is.InRange(S.radiusMin, S.radiusMax));
                    Assert.That(r.RadiusZ / r.Radius, Is.InRange(S.radiusZFactorMin - 1e-4f, S.radiusZFactorMax + 1e-4f), "rocks are wider than long");
                    Assert.That(r.Height, Is.InRange(S.heightMin - 1e-4f, S.heightMax + 1e-4f));
                    Assert.That(r.Variant, Is.InRange(0, S.variantCount - 1));
                }
        }

        [Test]
        public void RockCount_ScalesWithTrackWidth()
        {
            var wide = new DuneFieldSettings { trackHalfWidth = T.trackHalfWidth * 10f };
            double normal = 0, scaled = 0;
            for (int seed = 0; seed < 5; seed++)
            {
                normal += Rocks(seed).Count;
                scaled += Rocks(seed, wide).Count;
            }

            Assert.That(scaled / normal, Is.InRange(6.0, 14.0));
        }

        [Test]
        public void RockDensity_IncreasesWithDistance()
        {
            int firstThird = 0, lastThird = 0;
            float zoneStart = S.startClearance, zoneEnd = T.DuneZoneEnd, third = (zoneEnd - zoneStart) / 3f;
            foreach (var (_, rocks) in Many().Take(10))
                foreach (var r in rocks)
                {
                    if (r.Z < zoneStart + third) firstThird++;
                    else if (r.Z > zoneEnd - third) lastThird++;
                }

            Assert.Greater(lastThird, firstThird * 1.4f,  $"first third: {firstThird}, last third: {lastThird}");
        }

        [Test]
        public void RockDensity_RampDependsOnProgress_NotOnAbsoluteDistance()
        {
            // krótsza trasa: ten sam stosunek gęstości koniec/początek (rampa liczona od postępu, nie od metrów)
            var shortTrack = new DuneFieldSettings { trackLength = 2000f };
            int first = 0, last = 0;
            for (int seed = 0; seed < 10; seed++)
            {
                var rocks = Rocks(seed, shortTrack);
                float zoneStart = S.startClearance, zoneEnd = shortTrack.DuneZoneEnd, third = (zoneEnd - zoneStart) / 3f;
                foreach (var r in rocks)
                {
                    if (r.Z < zoneStart + third) first++;
                    else if (r.Z > zoneEnd - third) last++;
                }
            }

            Assert.Greater(last, first * 1.4f, "more rocks later (start is already hard, so the ramp is flatter)");
        }

        [Test]
        public void RocksSpanWholeTrack_ForAnyTrackLength()
        {
            foreach (float length in new[] { 1500f, 5000f, 9000f })
            {
                var terrain = new DuneFieldSettings { trackLength = length };
                var rocks = Rocks(1, terrain);
                Assert.Greater(rocks.Max(r => r.Z), terrain.DuneZoneEnd - 300f, $"length={length}");
            }
        }

        [Test]
        public void Validate_RejectsPassGapNarrowerThanShip()
        {
            var s = new ObstacleSettings { shipRadius = 2f, minPassGap = 3f };

            Assert.Throws<ArgumentException>(() => s.Validate(36f));
            Assert.DoesNotThrow(() => new ObstacleSettings().Validate(36f));
        }
    }
}
