using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Analityczny profil trasy h(z):
    /// <code>
    ///   h(z) = E(z)·D(z) + M(z)
    ///   D(z) = Σ Aᵢ·sin(ωᵢ·z + φᵢ)   — wydmy (losowane z seeda)
    ///   E(z) ∈ [0,1]                 — obwiednia: 0 na płaskim starcie, łagodne wejście/wyjście (smootherstep)
    ///   M(z) = P·t³, t = (z − z_góry)/L — wielka góra kończąca się rampą startową
    /// </code>
    /// Amplitudy są skalowane tak, by nachylenie w strefie wydm nigdy nie przekroczyło
    /// <see cref="DuneSettings.maxDuneSlope"/> — dzięki temu każda losowa trasa jest przejezdna.
    /// </summary>
    public class DuneProfile : IHeightProfile
    {
        const double SlopeSafetyFactor = 0.97;
        const double SlopeSampleStep = 0.1;

        readonly double fadeInStart;
        readonly double fadeInEnd;
        readonly double fadeOutStart;
        readonly double mountainStart;
        readonly double trackEnd;
        readonly double mountainLength;
        readonly double peakHeight;
        readonly double blendLength;

        readonly double[] amplitude;
        readonly double[] omega;
        readonly double[] phase;

        public int Seed { get; }
        public float TrackEnd => (float)trackEnd;
        public float MountainStart => (float)mountainStart;
        public float PeakHeight => (float)peakHeight;

        public DuneProfile(DuneSettings settings, int seed)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            Validate(settings);

            Seed = seed;
            blendLength = settings.blendLength;
            trackEnd = settings.trackLength;
            mountainLength = settings.mountainLength;
            peakHeight = settings.peakHeight;
            mountainStart = trackEnd - mountainLength;
            fadeInStart = settings.startFlatLength;
            fadeInEnd = fadeInStart + blendLength;
            fadeOutStart = mountainStart - blendLength;

            int n = settings.waveCount;
            amplitude = new double[n];
            omega = new double[n];
            phase = new double[n];

            var rng = new Random(seed);
            for (int i = 0; i < n; i++)
            {
                double wavelength = Lerp(settings.minWavelength, settings.maxWavelength, rng.NextDouble());
                double factor = Lerp(settings.minAmplitudeFactor, 1.0, rng.NextDouble());
                omega[i] = 2 * Math.PI / wavelength;
                phase[i] = rng.NextDouble() * 2 * Math.PI;
                // amplituda proporcjonalna do długości fali → każda fala ma podobny wkład w nachylenie
                amplitude[i] = factor * wavelength;
            }

            NormalizeToMaxSlope(settings.maxDuneSlope);
        }

        public float Height(float z)
        {
            double zd = z;
            Envelope(zd, out double e, out _, out _);
            Dunes(zd, out double d, out _, out _);
            Mountain(zd, out double m, out _, out _);
            return (float)(e * d + m);
        }

        public float Slope(float z)
        {
            double zd = z;
            Envelope(zd, out double e, out double e1, out _);
            Dunes(zd, out double d, out double d1, out _);
            Mountain(zd, out _, out double m1, out _);
            return (float)(e1 * d + e * d1 + m1);
        }

        public float SecondDerivative(float z)
        {
            double zd = z;
            Envelope(zd, out double e, out double e1, out double e2);
            Dunes(zd, out double d, out double d1, out double d2);
            Mountain(zd, out _, out _, out double m2);
            return (float)(e2 * d + 2 * e1 * d1 + e * d2 + m2);
        }

        static void Validate(DuneSettings s)
        {
            if (s.waveCount < 1) throw new ArgumentException("waveCount must be >= 1");
            if (s.minWavelength <= 0 || s.maxWavelength < s.minWavelength)
                throw new ArgumentException("Invalid wavelength range");
            if (s.blendLength <= 0) throw new ArgumentException("blendLength must be > 0");
            if (s.mountainLength <= 0) throw new ArgumentException("mountainLength must be > 0");
            if (s.peakHeight <= 0) throw new ArgumentException("peakHeight must be > 0");
            if (s.maxDuneSlope <= 0) throw new ArgumentException("maxDuneSlope must be > 0");
            if (s.minAmplitudeFactor <= 0 || s.minAmplitudeFactor > 1)
                throw new ArgumentException("minAmplitudeFactor must be in (0, 1]");
            if (s.startFlatLength < 0) throw new ArgumentException("startFlatLength must be >= 0");
            if (s.startFlatLength + 2 * s.blendLength + s.mountainLength > s.trackLength)
                throw new ArgumentException("trackLength is too short for start, blend and mountain zones");
        }

        /// <summary>
        /// Skaluje amplitudy tak, by max |d(E·D)/dz| w strefie wydm = SlopeSafetyFactor · maxSlope.
        /// Nachylenie jest liniowe względem amplitud, więc wystarczy jedno przeskalowanie.
        /// </summary>
        void NormalizeToMaxSlope(double maxSlope)
        {
            double maxFound = 0;
            for (double z = fadeInStart; z <= mountainStart; z += SlopeSampleStep)
            {
                Envelope(z, out double e, out double e1, out _);
                Dunes(z, out double d, out double d1, out _);
                maxFound = Math.Max(maxFound, Math.Abs(e1 * d + e * d1));
            }

            if (maxFound <= 0) return;
            double scale = SlopeSafetyFactor * maxSlope / maxFound;
            for (int i = 0; i < amplitude.Length; i++) amplitude[i] *= scale;
        }

        void Envelope(double z, out double e, out double e1, out double e2)
        {
            if (z <= fadeInStart || z >= mountainStart) { e = e1 = e2 = 0; return; }

            if (z < fadeInEnd)
            {
                double t = (z - fadeInStart) / blendLength;
                e = Smooth.Step(t);
                e1 = Smooth.StepD1(t) / blendLength;
                e2 = Smooth.StepD2(t) / (blendLength * blendLength);
                return;
            }

            if (z > fadeOutStart)
            {
                double t = (mountainStart - z) / blendLength;
                e = Smooth.Step(t);
                e1 = -Smooth.StepD1(t) / blendLength;
                e2 = Smooth.StepD2(t) / (blendLength * blendLength);
                return;
            }

            e = 1; e1 = e2 = 0;
        }

        void Dunes(double z, out double d, out double d1, out double d2)
        {
            d = d1 = d2 = 0;
            for (int i = 0; i < amplitude.Length; i++)
            {
                double arg = omega[i] * z + phase[i];
                double s = Math.Sin(arg), c = Math.Cos(arg);
                d += amplitude[i] * s;
                d1 += amplitude[i] * omega[i] * c;
                d2 -= amplitude[i] * omega[i] * omega[i] * s;
            }
        }

        void Mountain(double z, out double m, out double m1, out double m2)
        {
            if (z <= mountainStart) { m = m1 = m2 = 0; return; }
            if (z > trackEnd) { m = peakHeight; m1 = m2 = 0; return; }

            double t = (z - mountainStart) / mountainLength;
            m = peakHeight * t * t * t;
            m1 = 3 * peakHeight * t * t / mountainLength;
            m2 = 6 * peakHeight * t / (mountainLength * mountainLength);
        }

        static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
