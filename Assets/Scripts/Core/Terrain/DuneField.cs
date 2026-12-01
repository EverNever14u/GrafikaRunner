using System;
using System.Collections.Generic;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Teren toru v2:
    /// <code>
    ///   h(x, z) = B(x, z)·E(z)   — łagodny szum bazowy, wygaszony na starcie i przed górą
    ///           + Σ Dᵢ(x, z)     — wydmy (pojedyncze + grzbiety) z <see cref="DuneLayoutGenerator"/>
    ///           + M(z)           — wielka góra P·t³ na całą szerokość, kończąca się rampą
    /// </code>
    /// Wydmy są wyszukiwane przez indeks przestrzenny po z (kubełki), więc zapytanie jest tanie.
    /// </summary>
    public class DuneField : ITerrainField
    {
        const float BucketSize = 25f;

        readonly DuneFieldSettings s;
        readonly DuneFeature[] features;
        readonly List<DuneFeature>[] buckets;
        readonly int seed;

        public int Seed => seed;
        public float TrackHalfWidth => s.trackHalfWidth;
        public float TrackEnd => s.trackLength;
        public float MountainStart => s.MountainStart;
        public float PeakHeight => s.peakHeight;
        public IReadOnlyList<DuneFeature> Features => features;

        public DuneField(DuneFieldSettings settings, int seed)
            : this(settings, seed, settings == null ? null : new DuneLayoutGenerator(settings, seed).Generate())
        {
        }

        public DuneField(DuneFieldSettings settings, int seed, IReadOnlyList<DuneFeature> features)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            if (features == null) throw new ArgumentNullException(nameof(features));
            if (s.startFlatLength + 2 * s.blendLength > s.MountainStart)
                throw new ArgumentException("trackLength is too short for start, blend and mountain zones");

            this.seed = seed;
            this.features = new DuneFeature[features.Count];
            for (int i = 0; i < features.Count; i++) this.features[i] = features[i];

            int bucketCount = (int)Math.Ceiling(s.trackLength / BucketSize) + 1;
            buckets = new List<DuneFeature>[bucketCount];
            for (int i = 0; i < bucketCount; i++) buckets[i] = new List<DuneFeature>();
            foreach (var f in this.features)
            {
                int first = Math.Max(0, (int)Math.Floor(f.MinZ / BucketSize));
                int last = Math.Min(bucketCount - 1, (int)Math.Floor(f.MaxZ / BucketSize));
                for (int b = first; b <= last; b++) buckets[b].Add(f);
            }
        }

        public float Height(float x, float z) => Sample(x, z).Height;

        public TerrainSample Sample(float x, float z)
        {
            var result = BaseSample(x, z);
            int b = (int)Math.Floor(z / BucketSize);
            if (b >= 0 && b < buckets.Length)
                foreach (var f in buckets[b]) result += f.Sample(x, z);
            return result;
        }

        /// <summary>Teren bez wydm (szum bazowy + góra).</summary>
        public float BaseHeight(float x, float z) => BaseSample(x, z).Height;

        /// <summary>Referencyjna implementacja bez indeksu — do testów.</summary>
        internal TerrainSample SampleBruteForce(float x, float z)
        {
            var result = BaseSample(x, z);
            foreach (var f in features) result += f.Sample(x, z);
            return result;
        }

        TerrainSample BaseSample(float x, float z)
        {
            Envelope(z, out double e, out double e1);
            double h = 0, dx = 0, dz = 0;
            if (e > 0 || e1 != 0)
            {
                Noise(x * s.baseNoiseScale, z * s.baseNoiseScale, out double n, out double nx, out double nz);
                double a = s.baseNoiseAmplitude;
                h = a * n * e;
                dx = a * nx * s.baseNoiseScale * e;
                dz = a * (nz * s.baseNoiseScale * e + n * e1);
            }

            Mountain(z, out double m, out double m1);
            return new TerrainSample((float)(h + m), (float)dx, (float)(dz + m1));
        }

        void Envelope(double z, out double e, out double e1)
        {
            double inStart = s.startFlatLength, inEnd = inStart + s.blendLength;
            double outEnd = s.MountainStart, outStart = outEnd - s.blendLength;
            if (z <= inStart || z >= outEnd) { e = 0; e1 = 0; return; }
            if (z < inEnd)
            {
                double t = (z - inStart) / s.blendLength;
                e = Smooth.Step(t); e1 = Smooth.StepD1(t) / s.blendLength; return;
            }
            if (z > outStart)
            {
                double t = (outEnd - z) / s.blendLength;
                e = Smooth.Step(t); e1 = -Smooth.StepD1(t) / s.blendLength; return;
            }
            e = 1; e1 = 0;
        }

        void Mountain(double z, out double m, out double m1)
        {
            double start = s.MountainStart, length = s.mountainLength, peak = s.peakHeight;
            if (z <= start) { m = 0; m1 = 0; return; }
            if (z > s.trackLength) { m = peak; m1 = 0; return; }
            double t = (z - start) / length;
            m = peak * t * t * t;
            m1 = 3 * peak * t * t / length;
        }

        /// <summary>Gładki szum wartości w [-1, 1] z analitycznym gradientem.</summary>
        void Noise(double x, double z, out double n, out double nx, out double nz)
        {
            int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
            double fx = x - x0, fz = z - z0;
            double sx = Smooth.Step(fx), sz = Smooth.Step(fz);
            double dsx = Smooth.StepD1(fx), dsz = Smooth.StepD1(fz);

            double a = Hash(x0, z0), b = Hash(x0 + 1, z0), c = Hash(x0, z0 + 1), d = Hash(x0 + 1, z0 + 1);
            double k = a - b - c + d;

            n = a + (b - a) * sx + (c - a) * sz + k * sx * sz;
            nx = ((b - a) + k * sz) * dsx;
            nz = ((c - a) + k * sx) * dsz;
        }

        double Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (double)0xFFFFFF * 2.0 - 1.0;
            }
        }
    }
}
