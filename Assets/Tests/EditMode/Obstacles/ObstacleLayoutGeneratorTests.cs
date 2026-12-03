using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class ObstacleLayoutGeneratorTests
    {
        static readonly ObstacleSettings R = new ObstacleSettings();
        static readonly EncounterSettings E = new EncounterSettings();
        static readonly DuneFieldSettings T = new DuneFieldSettings();
        static readonly float[] Times = { 0f, 0.37f, 0.9f, 1.4f, 2.1f, 2.75f, 3.3f, 4.2f, 5.1f };

        static (ObstacleLayout layout, DuneField field) Generate(int seed, DuneFieldSettings terrain = null)
        {
            terrain ??= T;
            var field = new DuneField(terrain, seed);
            var layout = new ObstacleLayoutGenerator(R, E, field, R.startClearance, terrain.DuneZoneEnd, seed).Generate();
            return (layout, field);
        }

        static IEnumerable<(int seed, ObstacleLayout layout, DuneField field)> Many(int count = 12)
        {
            for (int seed = 0; seed < count; seed++)
            {
                var (layout, field) = Generate(seed);
                yield return (seed, layout, field);
            }
        }

        [Test]
        public void Generate_IsDeterministic()
        {
            var a = Generate(3).layout; var b = Generate(3).layout;

            Assert.AreEqual(a.Rocks.Count, b.Rocks.Count);
            Assert.AreEqual(a.Drones.Count, b.Drones.Count);
            Assert.AreEqual(a.Crawlers.Count, b.Crawlers.Count);
            for (int i = 0; i < a.Drones.Count; i++) Assert.AreEqual(a.Drones[i].Z, b.Drones[i].Z, 1e-5f);
        }

        [Test]
        public void EveryLayout_HasAllObstacleTypes()
        {
            foreach (var (seed, layout, _) in Many())
            {
                Assert.Greater(layout.Rocks.Count, 0, $"seed={seed}");
                Assert.Greater(layout.Walls.Count, 0, $"seed={seed}");
                Assert.Greater(layout.Drones.Count, 0, $"seed={seed}");
                Assert.Greater(layout.Crawlers.Count, 0, $"seed={seed}");
            }
        }

        [Test]
        public void Obstacles_MatchSectionTheme()
        {
            foreach (var (seed, layout, _) in Many())
            {
                foreach (var d in layout.Drones)
                    Assert.Greater(E.sections.MixFor(layout.SectionAt(d.Z).Type).drones, 0f, $"seed={seed} drone z={d.Z}");
                foreach (var c in layout.Crawlers)
                    Assert.Greater(E.sections.MixFor(layout.SectionAt(c.Z).Type).crawlers, 0f, $"seed={seed} crawler z={c.Z}");
                foreach (var w in layout.Walls)
                    Assert.Greater(E.sections.MixFor(layout.SectionAt(w.Z).Type).walls, 0f, $"seed={seed} wall z={w.Z}");
            }
        }

        [Test]
        public void RockFieldSections_HaveMoreRocks_ThanCalmSections()
        {
            double rockFieldRocks = 0, rockFieldLength = 0, calmRocks = 0, calmLength = 0;
            foreach (var (_, layout, _) in Many())
                foreach (var s in layout.Sections)
                {
                    int count = layout.Rocks.Count(r => r.Z >= s.Start && r.Z < s.End);
                    if (s.Type == SectionType.RockField) { rockFieldRocks += count; rockFieldLength += s.Length; }
                    if (s.Type == SectionType.Calm) { calmRocks += count; calmLength += s.Length; }
                }

            Assert.Greater(rockFieldRocks / rockFieldLength, 3 * (calmRocks / Math.Max(1, calmLength)));
        }

        [Test]
        public void GroundIsAlwaysPassable_AtEveryPlace_AndEveryMoment()
        {
            foreach (var (seed, layout, _) in Many(8))
                for (float z = 0f; z < T.trackLength; z += 1f)
                foreach (float t in Times)
                {
                    var intervals = new List<(float, float)>();
                    foreach (var r in layout.Rocks)
                        if (Math.Abs(r.Z - z) <= r.RadiusZ) intervals.Add((r.X - r.Radius, r.X + r.Radius));
                    foreach (var c in layout.Crawlers)
                        if (Math.Abs(c.Z - z) <= c.Radius) intervals.Add((c.XAt(t) - c.Radius, c.XAt(t) + c.Radius));
                    float gap = DuneLayoutGenerator.MaxFreeGap(intervals, -T.trackHalfWidth, T.trackHalfWidth);
                    Assert.GreaterOrEqual(gap, R.minPassGap - 1e-3f, $"seed={seed} z={z} t={t}");
                }
        }

        [Test]
        public void Walls_BlockTheTrack_ExceptForTheirGaps()
        {
            foreach (var (seed, layout, _) in Many())
                foreach (var w in layout.Walls)
                {
                    Assert.GreaterOrEqual(w.GapWidth, R.minPassGap, $"seed={seed}");
                    var intervals = layout.Rocks.Where(r => Math.Abs(r.Z - w.Z) <= r.RadiusZ)
                        .Select(r => (r.X - r.Radius, r.X + r.Radius)).ToList();
                    float gap = DuneLayoutGenerator.MaxFreeGap(intervals, -T.trackHalfWidth, T.trackHalfWidth);
                    Assert.That(gap, Is.InRange(R.minPassGap - 1e-3f, w.GapWidth + 0.5f), $"seed={seed} wall z={w.Z}: only the gaps are free");
                    // każda przerwa jest naprawdę wolna
                    foreach (float c in w.GapCenters)
                        Assert.IsFalse(intervals.Any(i => i.Item1 < c && c < i.Item2), $"seed={seed} wall z={w.Z}: gap at x={c} blocked");
                }
        }

        [Test]
        public void Walls_HaveTwoGaps_SoTheNearestIsAlwaysWithinReach()
        {
            // jedna przerwa przy krawędzi bywała nie do osiągnięcia z drugiego końca toru — dwie, po jednej w każdej połowie
            int walls = 0;
            foreach (var (seed, layout, _) in Many())
                foreach (var w in layout.Walls)
                {
                    walls++;
                    Assert.AreEqual(2, w.GapCenters.Count, $"seed={seed}");
                    Assert.Greater(Math.Abs(w.GapCenters[1] - w.GapCenters[0]), w.GapWidth + 4f, "two separate gaps");
                    for (float x = -T.trackHalfWidth; x <= T.trackHalfWidth; x += 1f)
                    {
                        float nearest = w.GapCenters.Min(c => Math.Abs(c - x));
                        Assert.LessOrEqual(nearest, 0.75f * T.trackHalfWidth, $"seed={seed} wall z={w.Z} x={x}");
                    }
                }
            Assert.Greater(walls, 0, "some walls in the sample");
        }

        [Test]
        public void Walls_AreNeverHiddenRightBehindARidge()
        {
            // ściana tuż za grzbietem nieomijalnej wydmy jest niewidoczna, dopóki statek nie przeskoczy grzbietu — nieuczciwe
            foreach (var (seed, layout, field) in Many())
                foreach (var w in layout.Walls)
                    foreach (var ridge in field.Features.Where(f => f.Kind == DuneKind.Ridge))
                    {
                        float behind = w.Z - ridge.CrestZ;
                        Assert.IsFalse(behind > -5f && behind < E.walls.minDistanceAfterRidge,
                            $"seed={seed} wall z={w.Z} is {behind:F1} m behind ridge crest z={ridge.CrestZ}");
                    }
        }

        [Test]
        public void WallPieces_VisuallyOverlap_SoTheWallLooksSolid()
        {
            // model skały jest nieregularny (mniejszy niż elipsa zderzenia) — fragmenty ściany muszą wizualnie na siebie nachodzić,
            // inaczej gracz zobaczy „przejście”, którego nie ma
            foreach (var (seed, layout, _) in Many())
                foreach (var w in layout.Walls)
                {
                    var pieces = layout.Rocks.Where(r => Math.Abs(r.Z - w.Z) < 1e-3f).OrderBy(r => r.X).ToList();
                    for (int i = 1; i < pieces.Count; i++)
                    {
                        var a = pieces[i - 1]; var b = pieces[i];
                        bool sameSideOfGap = !w.GapCenters.Any(c => a.X < c && c < b.X);
                        if (!sameSideOfGap) continue;
                        float visualReach = (a.Radius * a.VisualScaleX + b.Radius * b.VisualScaleX) * R.rockVisualScale;
                        Assert.Greater(visualReach, (b.X - a.X) * 1.2f, $"seed={seed} wall z={w.Z}");
                    }
                }
        }

        [Test]
        public void WallGap_StaysClearlyVisible_DespiteBiggerModels()
        {
            foreach (var (seed, layout, _) in Many())
                foreach (var w in layout.Walls)
                foreach (float c in w.GapCenters)
                {
                    var pieces = layout.Rocks.Where(r => Math.Abs(r.Z - w.Z) < 1e-3f).ToList();
                    var left = pieces.Where(r => r.X < c).OrderByDescending(r => r.X).FirstOrDefault();
                    var right = pieces.Where(r => r.X > c).OrderBy(r => r.X).FirstOrDefault();
                    float leftEdge = pieces.Any(r => r.X < c) ? left.X + left.Radius * left.VisualScaleX * R.rockVisualScale : -T.trackHalfWidth;
                    float rightEdge = pieces.Any(r => r.X > c) ? right.X - right.Radius * right.VisualScaleX * R.rockVisualScale : T.trackHalfWidth;
                    Assert.GreaterOrEqual(rightEdge - leftEdge, R.minPassGap * 0.6f, $"seed={seed} wall z={w.Z} gap x={c}: visible gap");
                }
        }

        [Test]
        public void Start_IsAlreadyChallenging()
        {
            foreach (var (seed, layout, _) in Many())
            {
                float from = R.startClearance, to = R.startClearance + 600f;
                int count = layout.Rocks.Count(r => r.Z > from && r.Z < to)
                            + layout.Drones.Count(d => d.Z > from && d.Z < to)
                            + layout.Crawlers.Count(c => c.Z > from && c.Z < to);
                Assert.GreaterOrEqual(count, 12, $"seed={seed}: only {count} obstacles in the first 600 m");
            }
        }

        [Test]
        public void Colliders_AreSmallerThanModels()
        {
            Assert.GreaterOrEqual(R.rockVisualScale, 1.2f, "rocks");
            Assert.GreaterOrEqual(E.drones.visualScale, 1.3f, "drones");
            Assert.GreaterOrEqual(E.crawlers.visualScale, 1.3f, "crawlers");
        }

        [Test]
        public void DronesAndCrawlers_AreBig()
        {
            Assert.GreaterOrEqual(E.drones.radius * E.drones.visualScale, 2.2f, "drone model radius");
            Assert.GreaterOrEqual(E.crawlers.radius * E.crawlers.visualScale, 2.8f, "crawler model radius");
        }

        [Test]
        public void Drones_NeverHitShipRidingOnGround()
        {
            float shipTopAboveGround = R.shipClearance + R.shipHeight;
            foreach (var (seed, layout, field) in Many())
                foreach (var d in layout.Drones)
                foreach (float t in Times)
                {
                    float x = d.XAt(t);
                    for (float dx = -d.Radius - R.shipRadius; dx <= d.Radius + R.shipRadius; dx += 0.5f)
                    for (float dz = -d.Radius - R.shipRadius; dz <= d.Radius + R.shipRadius; dz += 0.5f)
                    {
                        float ground = field.Height(x + dx, d.Z + dz);
                        Assert.Greater(d.YAt(t) - d.Radius, ground + shipTopAboveGround, $"seed={seed} drone z={d.Z} t={t}");
                    }
                }
        }

        [Test]
        public void Drones_CarryTallColumn_ByDefault()
        {
            foreach (var (seed, layout, _) in Many(3))
                foreach (var d in layout.Drones)
                    Assert.AreEqual(E.drones.ColumnHeight, d.ColumnHeight, 1e-4f, $"seed={seed}");
        }

        [Test]
        public void Drones_AreMostlyPlacedOverDuneCrests()
        {
            int nearCrest = 0, total = 0;
            foreach (var (_, layout, field) in Many())
            {
                var crests = field.Features.Select(f => f.CrestZ).ToList();
                foreach (var d in layout.Drones)
                {
                    total++;
                    if (crests.Any(c => d.Z - c > 0f && d.Z - c < 30f)) nearCrest++;
                }
            }

            Assert.Greater(nearCrest, total / 2, $"{nearCrest}/{total}");
        }

        [Test]
        public void Drones_And_Crawlers_StayInsideTrack()
        {
            foreach (var (seed, layout, _) in Many())
            {
                foreach (var d in layout.Drones)
                    Assert.LessOrEqual(Math.Abs(d.CenterX) + d.DriftX + d.Radius, T.trackHalfWidth + 1e-3f, $"seed={seed}");
                foreach (var c in layout.Crawlers)
                    Assert.LessOrEqual(Math.Abs(c.CenterX) + c.Amplitude + c.Radius, T.trackHalfWidth + 1e-3f, $"seed={seed}");
            }
        }

        [Test]
        public void NoObstacles_AtStart_OrOnMountain()
        {
            foreach (var (seed, layout, _) in Many())
            {
                var all = layout.Rocks.Cast<IObstacle>().Concat(layout.Drones.Cast<IObstacle>()).Concat(layout.Crawlers.Cast<IObstacle>());
                foreach (var o in all)
                {
                    Assert.GreaterOrEqual(o.MinZ, R.startClearance - 1e-3f, $"seed={seed}");
                    Assert.LessOrEqual(o.MaxZ, T.DuneZoneEnd + 1e-3f, $"seed={seed}");
                }
            }
        }

        [Test]
        public void Difficulty_GrowsAlongTrack()
        {
            int first = 0, last = 0;
            float start = R.startClearance, end = T.DuneZoneEnd, third = (end - start) / 3f;
            foreach (var (_, layout, _) in Many())
            {
                var zs = layout.Rocks.Select(r => r.Z).Concat(layout.Drones.Select(d => d.Z)).Concat(layout.Crawlers.Select(c => c.Z));
                foreach (float z in zs)
                {
                    if (z < start + third) first++;
                    else if (z > end - third) last++;
                }
            }

            Assert.Greater(last, first * 1.4f, $"first third {first}, last third {last}");
        }

        [Test]
        public void Validate_DefaultsAreValid_AndBadDroneHeightIsRejected()
        {
            Assert.DoesNotThrow(() => new EncounterSettings().Validate(T.trackHalfWidth, R));
            var bad = new EncounterSettings();
            bad.drones.altitudeMin = 1f; // dron tak nisko trafiłby statek jadący po ziemi
            Assert.Throws<ArgumentException>(() => bad.Validate(T.trackHalfWidth, R));
        }

        // ---------- tempo trasy (Etap 10a): przeszkody na sekundę, nie na metr ----------

        static ObstacleLayout Paced(int seed, out TrackPace pace)
        {
            pace = new TrackPace(30f, 75f, T.trackLength);
            var field = new DuneField(T, seed, pace);
            return new ObstacleLayoutGenerator(R, E, field, R.startClearance, T.DuneZoneEnd, seed).Generate();
        }

        static float LateToEarly(IEnumerable<float> zs, float mid)
        {
            var list = zs.ToList();
            float early = list.Count(z => z < mid), late = list.Count(z => z >= mid);
            return late / Math.Max(1f, early);
        }

        [Test]
        public void Pace_ThinsObstaclesOutWhereTheShipIsFaster()
        {
            float mid = 0.5f * (R.startClearance + T.DuneZoneEnd);
            var metre = new List<float>();
            var paced = new List<float>();
            for (int seed = 0; seed < 8; seed++)
            {
                var a = Generate(seed).layout;
                metre.AddRange(a.Drones.Select(d => d.Z).Concat(a.Crawlers.Select(c => c.Z)).Concat(a.Rocks.Select(r => r.Z)));
                var b = Paced(seed, out _);
                paced.AddRange(b.Drones.Select(d => d.Z).Concat(b.Crawlers.Select(c => c.Z)).Concat(b.Rocks.Select(r => r.Z)));
            }
            Assert.Less(LateToEarly(paced, mid), 0.75f * LateToEarly(metre, mid),
                "at high speed fewer obstacles per metre — difficulty grows gently per second, not twice over");
        }

        [Test]
        public void Pace_KeepsDronesAndCrawlersApart_ByReactionTime()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var layout = Paced(seed, out var pace);
                var drones = layout.Drones;
                for (int i = 0; i < drones.Count; i++)
                    for (int j = i + 1; j < drones.Count; j++)
                    {
                        float dx = drones[i].CenterX - drones[j].CenterX, dz = drones[i].Z - drones[j].Z;
                        float min = E.drones.minSpacing * pace.Scale(Math.Min(drones[i].Z, drones[j].Z));
                        Assert.GreaterOrEqual(Math.Sqrt(dx * dx + dz * dz), min - 1e-3f, $"seed {seed}");
                    }
                var crawlers = layout.Crawlers;
                for (int i = 1; i < crawlers.Count; i++)
                    Assert.GreaterOrEqual(crawlers[i].Z - crawlers[i - 1].Z,
                        E.crawlers.minSpacingZ * pace.Scale(crawlers[i - 1].Z) - 1e-3f, $"seed {seed}");
            }
        }

        // ---------- Etap 10c: drony na torze lotu, trudniejsza końcówka ----------

        const float Gravity = 20f;

        /// <summary>Czy dron przecina przewidziany lot statku (prędkość = tempo × <paramref name="speedFactor"/>) za którąś wydmą przed nim.</summary>
        static bool OnFlightPath(DroneSpec d, DuneField field, TrackPace pace, float speedFactor)
        {
            foreach (var dune in field.Features.Where(f => f.CrestZ < d.Z && d.Z - f.CrestZ < 250f))
            {
                float speed = pace.SpeedAt(dune.CrestZ) * speedFactor;
                if (!JumpPredictor.TryFind(field, d.CenterX, dune.MinZ - 20f, dune.CrestZ + 250f, speed, Gravity, out var jump,
                        launchNotBefore: dune.MinZ, minFlight: 8f))
                    continue;
                if (d.Z <= jump.LaunchZ || d.Z >= jump.LandZ) continue;
                float plate = jump.HeightAt(d.Z) + R.shipClearance;
                float highestBottom = d.BaseAltitude + d.DriftY - d.Radius;
                if (plate >= highestBottom && plate + R.shipHeight <= highestBottom + d.ColumnHeight) return true;
            }
            return false;
        }

        [Test]
        public void Drones_StandInTheFlightPath_ForSlowerAndFasterJumps()
        {
            // drony nie mogą stać tam, gdzie statek ląduje przed nimi i przejeżdża pod spodem — muszą być na torze lotu,
            // także gdy statek jest wolniejszy (np. po uderzeniu w zbocze): 80% i 100% prędkości docelowej
            int total = 0, onPath = 0;
            for (int seed = 0; seed < 8; seed++)
            {
                var pace = new TrackPace(30f, 75f, T.trackLength);
                var field = new DuneField(T, seed, pace);
                var layout = new ObstacleLayoutGenerator(R, E, field, R.startClearance, T.DuneZoneEnd, seed).Generate();
                foreach (var d in layout.Drones)
                {
                    total++;
                    // zawsze da się uciec nurkowaniem: spód drona nad statkiem jadącym po ziemi
                    float lowestBottom = d.BaseAltitude - d.DriftY - d.Radius;
                    Assert.Greater(lowestBottom, field.Height(d.CenterX, d.Z) + R.shipClearance + R.shipHeight + 0.5f - 1e-3f,
                        $"seed={seed} drone z={d.Z}: no room to dive under");
                    if (OnFlightPath(d, field, pace, 0.8f) && OnFlightPath(d, field, pace, 1f)) onPath++;
                }
            }
            Assert.Greater(total, 0);
            Assert.GreaterOrEqual(onPath, total * 0.85f, $"only {onPath}/{total} drones hit both a slower and a faster jump");
        }

        [Test]
        public void End_IsMuchHarder_PerSecond()
        {
            float a = R.startClearance, b = T.DuneZoneEnd, part = 0.2f * (b - a);
            double early = 0, late = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                var layout = Paced(seed, out var pace);
                var zs = layout.Rocks.Select(r => r.Z).Concat(layout.Drones.Select(d => d.Z)).Concat(layout.Crawlers.Select(c => c.Z)).ToList();
                // przeszkody na sekundę = liczba / czas przejazdu odcinka
                early += zs.Count(z => z < a + part) / (part / pace.SpeedAt(a + 0.5f * part));
                late += zs.Count(z => z > b - part) / (part / pace.SpeedAt(b - 0.5f * part));
            }
            Assert.GreaterOrEqual(late, 2.0 * early, "the last 20% must be much harder than the first 20%");
        }

        [Test]
        public void Difficulty_RampsLate_StartAndMiddleStayApproachable()
        {
            Assert.AreEqual(0f, ObstacleSettings.Ramp(0f, 2f), 1e-5f);
            Assert.AreEqual(0.25f, ObstacleSettings.Ramp(0.5f, 2f), 1e-5f, "half way only a quarter of the ramp");
            Assert.AreEqual(1f, ObstacleSettings.Ramp(1f, 2f), 1e-5f);
            Assert.AreEqual(0.5f, ObstacleSettings.Ramp(0.5f, 1f), 1e-5f, "exponent 1 = linear (old behaviour)");
        }
    }
}
