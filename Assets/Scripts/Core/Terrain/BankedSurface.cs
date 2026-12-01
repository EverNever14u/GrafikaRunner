using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Powierzchnia do wyświetlania: w pasie jazdy dokładnie pole terenu,
    /// poza nim skarpy z szumem (czysto wizualne — gracz nie wyjeżdża z pasa).
    /// </summary>
    public class BankedSurface
    {
        readonly ITerrainField field;
        readonly BankSettings banks;
        readonly int seed;

        public ITerrainField Field => field;
        public float TrackHalfWidth => field.TrackHalfWidth;

        public BankedSurface(ITerrainField field, BankSettings banks, int seed)
        {
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.banks = banks ?? throw new ArgumentNullException(nameof(banks));
            if (banks.bankWidth <= 0) throw new ArgumentException("bankWidth must be > 0");
            this.seed = seed;
        }

        public bool IsOnTrack(float x) => Math.Abs(x) <= field.TrackHalfWidth;

        public float Height(float x, float z)
        {
            float terrain = field.Height(x, z);
            double distanceFromTrack = Math.Abs(x) - field.TrackHalfWidth;
            if (distanceFromTrack <= 0) return terrain;

            double w = Smooth.Step(distanceFromTrack / banks.bankWidth);
            double noise = ValueNoise(x * banks.noiseScale, z * banks.noiseScale);
            return (float)(terrain + w * (banks.bankHeight + noise * banks.noiseAmplitude));
        }

        /// <summary>Gładki szum wartości w zakresie [0, 1].</summary>
        double ValueNoise(double x, double z)
        {
            int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
            double tx = Smooth.Step(x - x0), tz = Smooth.Step(z - z0);

            double a = Hash(x0, z0), b = Hash(x0 + 1, z0);
            double c = Hash(x0, z0 + 1), d = Hash(x0 + 1, z0 + 1);

            double ab = a + (b - a) * tx;
            double cd = c + (d - c) * tx;
            return ab + (cd - ab) * tz;
        }

        double Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (double)0xFFFFFF;
            }
        }
    }
}
