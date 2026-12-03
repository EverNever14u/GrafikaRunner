using System;
using System.Collections.Generic;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>Wynik generatora: sekcje i wszystkie przeszkody trasy.</summary>
    public class ObstacleLayout
    {
        public IReadOnlyList<Section> Sections;
        public IReadOnlyList<RockSpec> Rocks;
        public IReadOnlyList<WallSpec> Walls;
        public IReadOnlyList<DroneSpec> Drones;
        public IReadOnlyList<CrawlerSpec> Crawlers;

        public Section SectionAt(float z)
        {
            foreach (var s in Sections) if (z >= s.Start && z < s.End) return s;
            return Sections.Count > 0 ? Sections[Sections.Count - 1] : default;
        }

        public ObstacleField ToField() => new ObstacleField(Rocks, Drones, Crawlers);
    }

    /// <summary>
    /// Układa przeszkody sekcja po sekcji (<see cref="SectionPlanner"/>): ściany skalne, skały, crawlery i drony
    /// w proporcjach zależnych od typu sekcji i postępu trasy. Gwarancje:
    /// <list type="bullet">
    /// <item>po ziemi zawsze da się przejechać (skały i ściany — dokładnie; crawlery — jeden w danym miejscu, z dala od skał),</item>
    /// <item>drony nigdy nie trafiają statku jadącego po ziemi (wysokość liczona od najwyższego terenu pod nimi),</item>
    /// <item>drony stoją głównie nad grzbietami wydm — tam, gdzie statek wyskakuje,</item>
    /// <item>nic nie stoi na starcie ani na górze końcowej.</item>
    /// </list>
    /// </summary>
    public class ObstacleLayoutGenerator
    {
        readonly ObstacleSettings rockSettings;
        readonly EncounterSettings e;
        readonly ITerrainField field;
        readonly IReadOnlyList<DuneFeature> dunes;
        readonly float zStart, zEnd, halfWidth;
        readonly int seed;
        readonly TrackPace pace;
        readonly float gravity;
        readonly Random rng;

        public ObstacleLayoutGenerator(ObstacleSettings rocks, EncounterSettings encounters, DuneField field,
            float zStart, float zEnd, int seed, float gravity = 20f)
            : this(rocks, encounters, field, field?.Features, zStart, zEnd, seed, field?.Pace, gravity)
        {
        }

        public ObstacleLayoutGenerator(ObstacleSettings rocks, EncounterSettings encounters, ITerrainField field,
            IReadOnlyList<DuneFeature> dunes, float zStart, float zEnd, int seed, TrackPace pace = null, float gravity = 20f)
        {
            rockSettings = rocks ?? throw new ArgumentNullException(nameof(rocks));
            e = encounters ?? throw new ArgumentNullException(nameof(encounters));
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.dunes = dunes ?? new DuneFeature[0];
            this.zStart = zStart;
            this.zEnd = zEnd;
            this.seed = seed;
            this.pace = pace ?? TrackPace.Constant;
            this.gravity = gravity > 0f ? gravity : 20f;
            halfWidth = field.TrackHalfWidth;
            rng = new Random(unchecked(seed * 69069 + 0x5eed));
        }

        public ObstacleLayout Generate()
        {
            var sections = new SectionPlanner(e.sections, zStart, zEnd, seed).Plan();
            var rocks = new RockPlacer(rockSettings, field, zStart, zEnd, seed, pace);
            var drones = new List<DroneSpec>();
            var crawlers = new List<CrawlerSpec>();

            // strefy „za grzbietem”: ściana stojąca tuż za grzbietem nieomijalnej wydmy byłaby niewidoczna do ostatniej chwili
            var blindZones = new List<(float, float)>();
            foreach (var dune in dunes)
                if (dune.Kind == DuneKind.Ridge)
                    blindZones.Add((dune.CrestZ - 5f, dune.CrestZ + e.walls.minDistanceAfterRidge));

            // 1) ściany (rezerwują pas wokół siebie), 2) skały — najpierw w całej trasie, żeby crawlery mogły ich unikać
            foreach (var s in sections)
            {
                var mix = e.sections.MixFor(s.Type);
                int walls = RandomCount(mix.walls);
                for (int i = 0; i < walls; i++) rocks.TryPlaceWall(s.Start, s.End, e.walls, blindZones);
            }
            foreach (var s in sections) rocks.PlaceRocks(s.Start, s.End, e.sections.MixFor(s.Type).rocks);

            // 3) crawlery i drony
            foreach (var s in sections)
            {
                var mix = e.sections.MixFor(s.Type);
                // rampa trudności: łagodny początek i środek, ostra końcówka (Etap 10c)
                float progress = ObstacleSettings.Ramp(rocks.Progress(0.5f * (s.Start + s.End)), rockSettings.difficultyExponent);
                PlaceCrawlers(s, mix.crawlers, progress, rocks, crawlers);
                PlaceDrones(s, mix.drones, progress, drones);
            }

            drones.Sort((a, b) => a.Z.CompareTo(b.Z));
            crawlers.Sort((a, b) => a.Z.CompareTo(b.Z));
            return new ObstacleLayout
            {
                Sections = sections,
                Rocks = rocks.Sorted(),
                Walls = rocks.Walls,
                Drones = drones.ToArray(),
                Crawlers = crawlers.ToArray()
            };
        }

        // ---------- crawlery ----------

        void PlaceCrawlers(Section s, float multiplier, float progress, RockPlacer rocks, List<CrawlerSpec> crawlers)
        {
            if (multiplier <= 0f) return;
            var c = e.crawlers;
            float per100m = Lerp(c.per100mStart, c.per100mEnd, progress);
            // tyle samo na sekundę jazdy, nie na metr — przy większej prędkości rzadziej (Etap 10a)
            int target = (int)Math.Round(per100m * s.Length / 100f * multiplier / pace.Scale(0.5f * (s.Start + s.End)));

            int placed = 0;
            for (int attempt = 0; attempt < target * 30 && placed < target; attempt++)
            {
                float z = Range(s.Start + c.radius, s.End - c.radius);
                if (z - c.radius < zStart || z + c.radius > zEnd) continue;

                bool spaced = true;
                foreach (var other in crawlers)
                    if (Math.Abs(other.Z - z) < c.minSpacingZ * pace.Scale(Math.Min(other.Z, z))) { spaced = false; break; }
                if (!spaced) continue;
                if (!rocks.IsClearInZ(z - c.radius - c.rockClearance, z + c.radius + c.rockClearance)) continue;

                float amplitude = Range(c.amplitudeMin, Math.Min(c.amplitudeMax, halfWidth - c.radius));
                float maxCenter = halfWidth - c.radius - amplitude;
                float centerX = Range(-maxCenter, maxCenter);
                if (!IsGentleRow(z, centerX - amplitude - c.radius, centerX + amplitude + c.radius, c.maxSlope)) continue;

                float baseY = field.Height(centerX, z);
                crawlers.Add(new CrawlerSpec(z, centerX, amplitude, Range(c.periodMin, c.periodMax),
                    Range(0f, 2f * (float)Math.PI), c.radius, c.height, baseY));
                placed++;
            }
        }

        bool IsGentleRow(float z, float xMin, float xMax, float maxSlope)
        {
            for (float x = xMin; x <= xMax; x += 2f)
            {
                var g = field.Sample(x, z);
                if (Math.Sqrt(g.DhDx * g.DhDx + g.DhDz * g.DhDz) > maxSlope) return false;
            }
            return true;
        }

        // ---------- drony ----------

        void PlaceDrones(Section s, float multiplier, float progress, List<DroneSpec> drones)
        {
            if (multiplier <= 0f) return;
            var d = e.drones;
            float per100m = Lerp(d.per100mStart, d.per100mEnd, progress);
            // tyle samo na sekundę jazdy, nie na metr — przy większej prędkości rzadziej (Etap 10a)
            int target = (int)Math.Round(per100m * s.Length / 100f * multiplier / pace.Scale(0.5f * (s.Start + s.End)));

            var crests = new List<DuneFeature>();
            foreach (var dune in dunes)
                if (dune.CrestZ > s.Start + d.radius && dune.CrestZ < s.End - d.radius)
                    crests.Add(dune);

            int placed = 0;
            for (int attempt = 0; attempt < target * 30 && placed < target; attempt++)
            {
                float z, x;
                float? flightAltitude = null;
                float maxCenter = halfWidth - d.driftX - d.radius;
                if (crests.Count > 0 && rng.NextDouble() < d.crestBias)
                {
                    // grzbiety najczęściej — przez nie przeskakuje każdy (pojedyncze wydmy zwykle się omija)
                    var ridges = crests.FindAll(c => c.Kind == DuneKind.Ridge);
                    var crest = ridges.Count > 0 && rng.NextDouble() < d.ridgeShare
                        ? ridges[rng.Next(ridges.Count)]
                        : crests[rng.Next(crests.Count)];
                    bool single = crest.Kind == DuneKind.Single;
                    x = single ? Clamp(crest.CenterX + Range(-4f, 4f), -maxCenter, maxCenter) : Range(-maxCenter, maxCenter);
                    // na torze lotu: przewidziany skok za grzbietem, dron przecina parabolę (unik: skręt albo nurkowanie)
                    if (TryFlightDrone(crest, x, d, out z, out float onPath)) flightAltitude = onPath;
                    else z = crest.CrestZ + Range(10f, 25f) * pace.Scale(crest.CrestZ); // brak skoku — za grzbietem jak wcześniej
                }
                else
                {
                    z = Range(s.Start, s.End);
                    x = Range(-maxCenter, maxCenter);
                }
                if (z - d.radius < Math.Max(zStart, s.Start) || z + d.radius > Math.Min(zEnd, s.End)) continue;

                bool spaced = true;
                foreach (var other in drones)
                {
                    float dx = other.CenterX - x, dz = other.Z - z;
                    float min = d.minSpacing * pace.Scale(Math.Min(other.Z, z));
                    if (dx * dx + dz * dz < min * min) { spaced = false; break; }
                }
                if (!spaced) continue;

                // wysokość od najwyższego terenu pod całym zasięgiem dryfu → statek na ziemi nigdy nie trafi drona
                float reach = d.driftX + d.radius + rockSettings.shipRadius;
                float highest = HighestGround(x - reach, x + reach, z - d.radius - rockSettings.shipRadius, z + d.radius + rockSettings.shipRadius);
                float altitude = flightAltitude ?? highest + Range(d.altitudeMin, d.altitudeMax) + d.driftY + d.radius;

                drones.Add(new DroneSpec(z, x, altitude, d.driftX, d.driftY, Range(d.periodMin, d.periodMax),
                    Range(0f, 2f * (float)Math.PI), d.radius, d.ColumnHeight));
                placed++;
            }
        }

        /// <summary>
        /// Dron na torze lotu: przewiduje skok statku przez wydmę (<see cref="JumpPredictor"/>, prędkość z tempa trasy) i stawia
        /// drona w środkowej części lotu tak, żeby płytka zderzenia statku wchodziła w kolumnę od spodu o
        /// flightOverlapMin–Max. Spód kolumny zostaje ≥ flightGroundClearance nad terenem — da się zanurkować pod drona.
        /// </summary>
        /// <summary>Krótsze podskoki (drobne nierówności podjazdu) to nie skok — dron stoi na torze prawdziwego wybicia.</summary>
        const float MinFlight = 8f;

        bool TryFlightDrone(DuneFeature dune, float x, DroneSettings d, out float z, out float altitude)
        {
            z = 0f; altitude = 0f;
            float speed = pace.SpeedAt(dune.CrestZ) * d.flightSpeedFactor;
            if (!JumpPredictor.TryFind(field, x, dune.MinZ - 20f, dune.CrestZ + 250f, speed, gravity, out var jump,
                    launchNotBefore: dune.MinZ, minFlight: MinFlight))
                return false;
            float flight = jump.LandZ - jump.LaunchZ;
            if (flight < MinFlight) return false;

            float shipR = rockSettings.shipRadius;
            float reach = d.driftX + d.radius + shipR;
            for (int i = 0; i < 6; i++)
            {
                z = jump.LaunchZ + flight * Range(0.25f, 0.7f);
                float plate = jump.HeightAt(z) + rockSettings.shipClearance;
                float highestBottom = plate - Range(d.flightOverlapMin, d.flightOverlapMax);
                float baseAltitude = highestBottom - d.driftY + d.radius;
                float lowestBottom = baseAltitude - d.driftY - d.radius;
                float ground = HighestGround(x - reach, x + reach, z - d.radius - shipR, z + d.radius + shipR);
                if (lowestBottom < ground + d.flightGroundClearance) continue;          // nie da się zanurkować pod spód
                if (highestBottom + d.ColumnHeight < plate + rockSettings.shipHeight) continue; // kolumna za niska
                altitude = baseAltitude;
                return true;
            }
            return false;
        }

        float HighestGround(float xMin, float xMax, float zMin, float zMax)
        {
            float highest = float.MinValue;
            for (float x = xMin; x <= xMax + 1e-3f; x += 0.5f)
            for (float z = zMin; z <= zMax + 1e-3f; z += 0.5f)
                highest = Math.Max(highest, field.Height(x, z));
            return highest;
        }

        // ---------- pomocnicze ----------

        /// <summary>Liczba całkowita o wartości oczekiwanej <paramref name="expected"/> (np. 1.5 → 1 lub 2).</summary>
        int RandomCount(float expected)
        {
            if (expected <= 0f) return 0;
            int whole = (int)Math.Floor(expected);
            return whole + (rng.NextDouble() < expected - whole ? 1 : 0);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float Clamp(float v, float min, float max) => Math.Min(Math.Max(v, min), max);
        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
