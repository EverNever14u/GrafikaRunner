using System;
using System.Collections.Generic;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Teren toru v2:
    /// <code>
    ///   h(x, z) = N(x, z)·E(z)   — nierówności: wielooktawowy szum (garby + zmarszczki), wygaszony na starcie i przed górą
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
        readonly FractalNoise2D detail;
        readonly int seed;

        public int Seed => seed;
        public float TrackHalfWidth => s.trackHalfWidth;
        public float TrackEnd => s.trackLength;
        public float MountainStart => s.MountainStart;
        public float PeakHeight => s.peakHeight;
        public IReadOnlyList<DuneFeature> Features => features;
        /// <summary>Tempo trasy, z którym wygenerowano wydmy — przeszkody liczą odstępy tak samo.</summary>
        public TrackPace Pace { get; private set; } = TrackPace.Constant;

        public DuneField(DuneFieldSettings settings, int seed, TrackPace pace = null)
            : this(settings, seed, GenerateLayout(settings, seed, pace))
        {
            Pace = pace ?? TrackPace.Constant;
        }

        public DuneField(DuneFieldSettings settings, int seed, IReadOnlyList<DuneFeature> features)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            if (features == null) throw new ArgumentNullException(nameof(features));
            s.Validate();

            this.seed = seed;
            detail = new FractalNoise2D(seed, s.detailAmplitude, s.detailScale, s.detailOctaves,
                s.detailLacunarity, s.detailGain);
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

        /// <summary>Teren bez wydm (nierówności + góra).</summary>
        public float BaseHeight(float x, float z) => BaseSample(x, z).Height;

        static IReadOnlyList<DuneFeature> GenerateLayout(DuneFieldSettings settings, int seed, TrackPace pace)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            settings.Validate();
            return new DuneLayoutGenerator(settings, seed, pace).Generate();
        }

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
                var n = detail.Sample(x, z);
                h = n.Height * e;
                dx = n.DhDx * e;
                dz = n.DhDz * e + n.Height * e1;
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
            if (z > s.trackLength)
            {
                // za szczytem (krawędź skoczni) góra łagodnie opada do poziomu pustyni
                double back = Math.Max(1.0, s.mountainBackLength);
                double u = (z - s.trackLength) / back;
                m = peak * (1.0 - Smooth.Step(u));
                m1 = -peak * Smooth.StepD1(u) / back;
                return;
            }
            double t = (z - start) / length;
            m = peak * t * t * t;
            m1 = 3 * peak * t * t / length;
        }
    }
}
