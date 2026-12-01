using System;
using System.Collections.Generic;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Rozmieszcza skały z seeda: gęstość na powierzchnię (szerszy tor = więcej skał), rosnąca z postępem trasy
    /// (im dalej, tym więcej skał — rampa liczona względnie, więc działa dla każdej długości), rytm odcinków,
    /// brak skał na starcie i za <c>zEnd</c> (góra), tylko na łagodnym terenie, bez nakładania się,
    /// a obok skał zawsze zostaje przejazd ≥ <see cref="ObstacleSettings.minPassGap"/>.
    /// </summary>
    public class RockPlacer
    {
        const double SquareMetersPerDensityUnit = 10000.0;
        const float BucketSize = 10f;

        readonly ObstacleSettings s;
        readonly ITerrainField field;
        readonly float zStart, zEnd, halfWidth;
        readonly Random rng;
        readonly List<RockSpec> rocks = new List<RockSpec>();
        // indeks przestrzenny po z — sprawdzamy tylko skały w pobliżu kandydata (długie i szerokie tory)
        readonly Dictionary<int, List<RockSpec>> buckets = new Dictionary<int, List<RockSpec>>();
        readonly List<RockSpec> nearby = new List<RockSpec>();

        public RockPlacer(ObstacleSettings settings, ITerrainField field, float zStart, float zEnd, int seed)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.zStart = zStart;
            this.zEnd = zEnd;
            halfWidth = field.TrackHalfWidth;
            // inny strumień losowy niż teren (ten sam seed nie może dawać skorelowanych układów)
            rng = new Random(unchecked(seed * 486187739 + 0x0b5a1));
        }

        public IReadOnlyList<RockSpec> Generate()
        {
            rocks.Clear();
            buckets.Clear();
            if (zEnd <= zStart) return rocks.ToArray();

            for (float sectionStart = zStart; sectionStart < zEnd; sectionStart += s.sectionLength)
            {
                float sectionEnd = Math.Min(sectionStart + s.sectionLength, zEnd);
                double area = (sectionEnd - sectionStart) * 2.0 * halfWidth / SquareMetersPerDensityUnit;
                float rhythm = Range(s.sectionDensityMin, s.sectionDensityMax);
                float progress = (0.5f * (sectionStart + sectionEnd) - zStart) / (zEnd - zStart);
                int target = (int)Math.Round(s.DensityAt(progress) * area * rhythm);

                int placed = 0;
                for (int i = 0; i < target * s.attemptsPerRock && placed < target; i++)
                    if (TryPlace(sectionStart, sectionEnd)) placed++;
            }

            rocks.Sort((a, b) => a.Z.CompareTo(b.Z));
            return rocks.ToArray();
        }

        bool TryPlace(float zMin, float zMax)
        {
            float radius = Range(s.radiusMin, s.radiusMax);
            float height = radius * Range(s.heightFactorMin, s.heightFactorMax);
            float x = Range(-halfWidth + radius, halfWidth - radius);
            float z = Range(zMin, zMax);
            int variant = rng.Next(s.variantCount);
            float yaw = Range(0f, 360f);

            if (z - radius < zStart || z + radius > zEnd) return false;

            var ground = field.Sample(x, z);
            if (Math.Sqrt(ground.DhDx * ground.DhDx + ground.DhDz * ground.DhDz) > s.maxPlacementSlope) return false;

            var candidate = new RockSpec(x, z, ground.Height, radius, height, variant, yaw);
            var neighbours = new List<RockSpec>();
            CollectNearby(z, radius + s.radiusMax + s.minSpacing);
            foreach (var r in nearby)
            {
                float dx = r.X - x, dz = r.Z - z;
                float minDistance = r.Radius + radius + s.minSpacing;
                if (dx * dx + dz * dz < minDistance * minDistance) return false;
                if (Math.Abs(dz) <= r.Radius + radius) neighbours.Add(r);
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
            float lo = candidate.Z - candidate.Radius, hi = candidate.Z + candidate.Radius;
            var breakpoints = new List<float> { lo, hi };
            foreach (var r in neighbours)
            {
                if (r.Z - r.Radius > lo && r.Z - r.Radius < hi) breakpoints.Add(r.Z - r.Radius);
                if (r.Z + r.Radius > lo && r.Z + r.Radius < hi) breakpoints.Add(r.Z + r.Radius);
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
                    if (Math.Abs(r.Z - z) <= r.Radius) intervals.Add((r.X - r.Radius, r.X + r.Radius));
                if (DuneLayoutGenerator.MaxFreeGap(intervals, -halfWidth, halfWidth) < s.minPassGap) return false;
            }
            return true;
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
