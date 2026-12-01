using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Gładki szum wartości (interpolacja smootherstep między losowymi wartościami w węzłach siatki).
    /// Zakres [-1, 1], klasa C2, gradient liczony analitycznie.
    /// </summary>
    public static class ValueNoise
    {
        /// <summary>Szum 1D: n(x) i dn/dx.</summary>
        public static void Noise1D(int seed, double x, out double n, out double dn)
        {
            int x0 = (int)Math.Floor(x);
            double f = x - x0;
            double a = Hash(seed, x0, 0), b = Hash(seed, x0 + 1, 0);
            n = a + (b - a) * Smooth.Step(f);
            dn = (b - a) * Smooth.StepD1(f);
        }

        /// <summary>Szum 2D: n(x, z), ∂n/∂x, ∂n/∂z.</summary>
        public static void Noise2D(int seed, double x, double z, out double n, out double nx, out double nz)
        {
            int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
            double fx = x - x0, fz = z - z0;
            double sx = Smooth.Step(fx), sz = Smooth.Step(fz);
            double dsx = Smooth.StepD1(fx), dsz = Smooth.StepD1(fz);

            double a = Hash(seed, x0, z0), b = Hash(seed, x0 + 1, z0);
            double c = Hash(seed, x0, z0 + 1), d = Hash(seed, x0 + 1, z0 + 1);
            double k = a - b - c + d;

            n = a + (b - a) * sx + (c - a) * sz + k * sx * sz;
            nx = ((b - a) + k * sz) * dsx;
            nz = ((c - a) + k * sx) * dsz;
        }

        /// <summary>
        /// Dwie oktawy szumu 1D znormalizowane do [-1, 1] — do nieregularnych linii (grzbiety, wahania wysokości).
        /// </summary>
        public static void Fractal1D(int seed, double x, out double n, out double dn)
        {
            Noise1D(seed, x, out double n1, out double d1);
            Noise1D(seed ^ 0x5bd1e995, x * 2.13 + 17.0, out double n2, out double d2);
            const double w2 = 0.45, norm = 1.0 / (1.0 + w2);
            n = (n1 + w2 * n2) * norm;
            dn = (d1 + w2 * 2.13 * d2) * norm;
        }

        static double Hash(int seed, int x, int z)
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

    /// <summary>
    /// Wielooktawowy szum 2D (fBm) — nierówności terenu w kilku skalach: od łagodnych garbów po drobne zmarszczki.
    /// Wysokość ograniczona przez <see cref="Amplitude"/>, nachylenie przez <see cref="MaxSlope"/>.
    /// </summary>
    public class FractalNoise2D
    {
        /// <summary>Ograniczenie |∂n/∂x| szumu wartości na jednostkę skali: 2 · max S' = 3.75.</summary>
        const double NoiseGradientBound = 3.75;

        readonly int seed;
        readonly double[] amplitudes;
        readonly double[] scales;

        public float Amplitude { get; }
        public float MaxSlope { get; }

        public FractalNoise2D(int seed, float amplitude, float baseScale, int octaves, float lacunarity, float gain)
        {
            if (amplitude < 0) throw new ArgumentException("amplitude must be >= 0");
            if (baseScale <= 0) throw new ArgumentException("baseScale must be > 0");
            if (octaves < 1) throw new ArgumentException("octaves must be >= 1");
            if (lacunarity <= 0 || gain <= 0) throw new ArgumentException("lacunarity and gain must be > 0");

            this.seed = seed;
            Amplitude = amplitude;
            amplitudes = new double[octaves];
            scales = new double[octaves];

            double weight = 1, total = 0;
            for (int i = 0; i < octaves; i++) { total += weight; weight *= gain; }

            weight = 1;
            double scale = baseScale, slope = 0;
            for (int i = 0; i < octaves; i++)
            {
                amplitudes[i] = amplitude * weight / total;
                scales[i] = scale;
                slope += amplitudes[i] * scale * NoiseGradientBound;
                weight *= gain;
                scale *= lacunarity;
            }
            MaxSlope = (float)slope;
        }

        public TerrainSample Sample(float x, float z)
        {
            double h = 0, dx = 0, dz = 0;
            for (int i = 0; i < amplitudes.Length; i++)
            {
                double s = scales[i];
                // przesunięcie między oktawami, żeby węzły siatek się nie pokrywały
                ValueNoise.Noise2D(seed + i * 7919, x * s + i * 31.7, z * s - i * 17.3,
                    out double n, out double nx, out double nz);
                h += amplitudes[i] * n;
                dx += amplitudes[i] * nx * s;
                dz += amplitudes[i] * nz * s;
            }
            return new TerrainSample((float)h, (float)dx, (float)dz);
        }
    }
}
