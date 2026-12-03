using System;
using System.Collections.Generic;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>Ściana skalna: rząd skał w poprzek toru z jedną przerwą.</summary>
    public readonly struct WallSpec
    {
        public readonly float Z;
        /// <summary>Środki przerw w ścianie (rosnąco po x) — po jednej w każdym pasie toru, żeby najbliższa była zawsze w zasięgu.</summary>
        public readonly IReadOnlyList<float> GapCenters;
        public readonly float GapWidth;

        public WallSpec(float z, IReadOnlyList<float> gapCenters, float gapWidth)
        {
            Z = z; GapCenters = gapCenters; GapWidth = gapWidth;
        }
    }

    /// <summary>
    /// Rozmieszcza skały z seeda: gęstość na powierzchnię (szerszy tor = więcej skał), rosnąca z postępem trasy,
    /// rytm odcinków, tylko na łagodnym terenie, bez nakładania się, a obok skał zawsze zostaje przejazd
    /// ≥ <see cref="ObstacleSettings.minPassGap"/>. Umie też postawić ścianę skalną z przerwą (<see cref="TryPlaceWall"/>).
    /// </summary>
    public class RockPlacer
    {
        const double SquareMetersPerDensityUnit = 10000.0;
        const float BucketSize = 10f;
        const float RhythmLength = 150f;
        /// <summary>Fragmenty ściany są wizualnie szersze, żeby nachodziły na siebie (ściana wygląda na litą).</summary>
        public const float WallVisualOverlap = 1f;

        readonly ObstacleSettings s;
        readonly ITerrainField field;
        readonly float zStart, zEnd, halfWidth;
        readonly Random rng;
        readonly TrackPace pace;
        readonly List<RockSpec> rocks = new List<RockSpec>();
        readonly List<WallSpec> walls = new List<WallSpec>();
        readonly List<(float min, float max)> reserved = new List<(float, float)>();
        // indeks przestrzenny po z — sprawdzamy tylko skały w pobliżu kandydata (długie i szerokie tory)
        readonly Dictionary<int, List<RockSpec>> buckets = new Dictionary<int, List<RockSpec>>();
        readonly List<RockSpec> nearby = new List<RockSpec>();

        public IReadOnlyList<RockSpec> Rocks => rocks;
        public IReadOnlyList<WallSpec> Walls => walls;

        /// <param name="pace">Tempo trasy: gęstość skał liczona na sekundę jazdy (przy większej prędkości rzadziej). Brak = na metr.</param>
        public RockPlacer(ObstacleSettings settings, ITerrainField field, float zStart, float zEnd, int seed, TrackPace pace = null)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.zStart = zStart;
            this.zEnd = zEnd;
            halfWidth = field.TrackHalfWidth;
            this.pace = pace ?? TrackPace.Constant;
            // inny strumień losowy niż teren (ten sam seed nie może dawać skorelowanych układów)
            rng = new Random(unchecked(seed * 486187739 + 0x0b5a1));
        }

        /// <summary>Skały na całej strefie (bez sekcji tematycznych) — posortowane po z.</summary>
        public IReadOnlyList<RockSpec> Generate()
        {
            PlaceRocks(zStart, zEnd, 1f);
            return Sorted();
        }

        public RockSpec[] Sorted()
        {
            var result = rocks.ToArray();
            Array.Sort(result, (a, b) => a.Z.CompareTo(b.Z));
            return result;
        }

        /// <summary>Rozmieszcza skały w zakresie z; gęstość = rampa wg postępu × <paramref name="multiplier"/> × rytm.</summary>
        public void PlaceRocks(float zMin, float zMax, float multiplier)
        {
            if (multiplier <= 0f) return;
            zMin = Math.Max(zMin, zStart);
            zMax = Math.Min(zMax, zEnd);
            for (float a = zMin; a < zMax; a += RhythmLength)
            {
                float b = Math.Min(a + RhythmLength, zMax);
                double area = (b - a) * 2.0 * halfWidth / SquareMetersPerDensityUnit;
                float rhythm = Range(s.sectionDensityMin, s.sectionDensityMax);
                float density = s.DensityAt(Progress(0.5f * (a + b))) / pace.Scale(0.5f * (a + b));
                int target = (int)Math.Round(density * multiplier * area * rhythm);

                int placed = 0;
                for (int i = 0; i < target * s.attemptsPerRock && placed < target; i++)
                    if (TryPlace(a, b)) placed++;
            }
        }

        public float Progress(float z) => zEnd > zStart ? Math.Min(Math.Max((z - zStart) / (zEnd - zStart), 0f), 1f) : 0f;

        /// <summary>Czy w zakresie z nie ma żadnej skały ani pasa zarezerwowanego przez ścianę.</summary>
        public bool IsClearInZ(float zMin, float zMax)
        {
            foreach (var (min, max) in reserved) if (zMin < max && min < zMax) return false;
            CollectNearby(0.5f * (zMin + zMax), 0.5f * (zMax - zMin) + s.radiusMax);
            foreach (var r in nearby) if (r.MinZ < zMax && zMin < r.MaxZ) return false;
            return true;
        }

        /// <summary>
        /// Próbuje postawić ścianę skalną w zakresie z: rząd stykających się skał w poprzek toru z jedną przerwą.
        /// Ściana stoi tylko na łagodnym terenie i rezerwuje pas wokół siebie (bez innych przeszkód).
        /// </summary>
        public bool TryPlaceWall(float zMin, float zMax, WallSettings w, IReadOnlyList<(float min, float max)> blindZones = null,
            int attempts = 20)
        {
            float lo = Math.Max(zMin, zStart + w.clearance), hi = Math.Min(zMax, zEnd - w.clearance);
            if (lo > hi) return false;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                float z = Range(lo, hi);
                if (InBlindZone(z, blindZones)) continue;
                if (!IsClearInZ(z - w.clearance, z + w.clearance) || !IsGentleBand(z, w.maxSlope)) continue;

                // tor dzielony na pasy, w każdym jedna przerwa (z losowym przesunięciem) — z każdego miejsca najbliższa
                // przerwa jest w zasięgu skrętu; przy jednej przerwie przy krawędzi bywało to nie do zdążenia
                float gap = Math.Max(w.gapWidth, s.minPassGap);
                int count = Math.Max(1, w.gapCount);
                float lane = 2f * halfWidth / count;
                float jitter = Math.Max(0f, (lane - gap) * 0.5f * w.gapJitter);
                var centers = new float[count];
                float from = -halfWidth;
                for (int i = 0; i < count; i++)
                {
                    centers[i] = -halfWidth + lane * (i + 0.5f) + Range(-jitter, jitter);
                    AddWallSegment(from, centers[i] - gap * 0.5f, z, w);
                    from = centers[i] + gap * 0.5f;
                }
                AddWallSegment(from, halfWidth, z, w);

                walls.Add(new WallSpec(z, centers, gap));
                reserved.Add((z - w.clearance, z + w.clearance));
                return true;
            }
            return false;
        }

        static bool InBlindZone(float z, IReadOnlyList<(float min, float max)> zones)
        {
            if (zones == null) return false;
            foreach (var (min, max) in zones) if (z > min && z < max) return true;
            return false;
        }

        void AddWallSegment(float a, float b, float z, WallSettings w)
        {
            float length = b - a;
            if (length < 0.5f) return; // przerwa przy samej krawędzi toru
            float averageWidth = w.pieceRadiusMin + w.pieceRadiusMax;
            int pieces = Math.Max(1, (int)Math.Round(length / averageWidth));
            float pieceHalfWidth = length / pieces * 0.5f;
            for (int i = 0; i < pieces; i++)
            {
                float x = a + pieceHalfWidth * (2 * i + 1);
                var ground = field.Sample(x, z);
                Add(new RockSpec(x, z, ground.Height, pieceHalfWidth, Range(w.heightMin, w.heightMax),
                    rng.Next(s.variantCount), rng.Next(2) * 180f, Range(w.radiusZMin, w.radiusZMax), WallVisualOverlap));
            }
        }

        bool IsGentleBand(float z, float maxSlope)
        {
            for (float x = -halfWidth; x <= halfWidth; x += 4f)
            {
                var g = field.Sample(x, z);
                if (Math.Sqrt(g.DhDx * g.DhDx + g.DhDz * g.DhDz) > maxSlope) return false;
            }
            return true;
        }

        bool TryPlace(float zMin, float zMax)
        {
            float radius = Range(s.radiusMin, s.radiusMax);
            float radiusZ = radius * Range(s.radiusZFactorMin, s.radiusZFactorMax);
            float height = Range(s.heightMin, s.heightMax);
            float x = Range(-halfWidth + radius, halfWidth - radius);
            float z = Range(zMin, zMax);
            int variant = rng.Next(s.variantCount);
            float yaw = rng.Next(2) * 180f; // tylko 0/180 — elipsa zderzenia zgodna z modelem

            if (z - radiusZ < zStart || z + radiusZ > zEnd) return false;
            foreach (var (min, max) in reserved) if (z - radiusZ < max && min < z + radiusZ) return false;

            var ground = field.Sample(x, z);
            if (Math.Sqrt(ground.DhDx * ground.DhDx + ground.DhDz * ground.DhDz) > s.maxPlacementSlope) return false;

            var candidate = new RockSpec(x, z, ground.Height, radius, height, variant, yaw, radiusZ);
            var neighbours = new List<RockSpec>();
            CollectNearby(z, radius + s.radiusMax + s.minSpacing);
            foreach (var r in nearby)
            {
                float dx = r.X - x, dz = r.Z - z;
                // odstęp liczony po okręgach opisanych (półszerokość ≥ półdługość) — zachowawczo
                float minDistance = r.Radius + radius + s.minSpacing;
                if (dx * dx + dz * dz < minDistance * minDistance) return false;
                if (Math.Abs(dz) <= r.RadiusZ + radiusZ) neighbours.Add(r);
            }

            if (neighbours.Count > 0 && !LeavesPassableGap(candidate, neighbours)) return false;
            Add(candidate);
            return true;
        }

        void Add(RockSpec rock)
        {
            rocks.Add(rock);
            int b = Bucket(rock.Z);
            if (!buckets.TryGetValue(b, out var list)) buckets[b] = list = new List<RockSpec>();
            list.Add(rock);
        }

        /// <summary>Skały, których środek leży w odległości ≤ reach (w z) od podanego z.</summary>
        void CollectNearby(float z, float reach)
        {
            nearby.Clear();
            for (int b = Bucket(z - reach); b <= Bucket(z + reach); b++)
                if (buckets.TryGetValue(b, out var list)) nearby.AddRange(list);
        }

        static int Bucket(float z) => (int)Math.Floor(z / BucketSize);

        /// <summary>
        /// Dokładne sprawdzenie przejazdu: zbiór skał „aktywnych” w danym z zmienia się tylko na ich krawędziach,
        /// więc wystarczy sprawdzić krawędzie i punkty pomiędzy nimi.
        /// </summary>
        bool LeavesPassableGap(RockSpec candidate, List<RockSpec> neighbours)
        {
            float lo = candidate.MinZ, hi = candidate.MaxZ;
            var breakpoints = new List<float> { lo, hi };
            foreach (var r in neighbours)
            {
                if (r.MinZ > lo && r.MinZ < hi) breakpoints.Add(r.MinZ);
                if (r.MaxZ > lo && r.MaxZ < hi) breakpoints.Add(r.MaxZ);
            }
            breakpoints.Sort();
            var probes = new List<float>(breakpoints);
            for (int i = 1; i < breakpoints.Count; i++) probes.Add(0.5f * (breakpoints[i - 1] + breakpoints[i]));

            var intervals = new List<(float, float)>();
            foreach (float z in probes)
            {
                intervals.Clear();
                intervals.Add((candidate.X - candidate.Radius, candidate.X + candidate.Radius));
                foreach (var r in neighbours)
                    if (Math.Abs(r.Z - z) <= r.RadiusZ) intervals.Add((r.X - r.Radius, r.X + r.Radius));
                if (DuneLayoutGenerator.MaxFreeGap(intervals, -halfWidth, halfWidth) < s.minPassGap) return false;
            }
            return true;
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
