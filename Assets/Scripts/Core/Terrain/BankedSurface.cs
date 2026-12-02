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

        readonly float farDunesFromZ;

        /// <param name="farDunesFromZ">Od tej odległości wzdłuż trasy dalekie wydmy rosną na całej szerokości (za końcem świata — za rampą).</param>
        public BankedSurface(ITerrainField field, BankSettings banks, int seed, float farDunesFromZ = float.PositiveInfinity)
        {
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.banks = banks ?? throw new ArgumentNullException(nameof(banks));
            if (banks.bankWidth <= 0) throw new ArgumentException("bankWidth must be > 0");
            this.seed = seed;
            this.farDunesFromZ = farDunesFromZ;
        }

        public bool IsOnTrack(float x) => Math.Abs(x) <= field.TrackHalfWidth;

        public float Height(float x, float z)
        {
            double height = field.Height(x, z);
            double distanceFromTrack = Math.Abs(x) - field.TrackHalfWidth;
            double beyondEnd = FarWeight(z - farDunesFromZ); // 0 przed końcem świata, 1 daleko za rampą
            if (distanceFromTrack > 0 && beyondEnd < 1)
            {
                // skarpy wzdłuż toru; za końcem świata wygasają (otwarta pustynia, bez korytarza za rampą)
                double w = Smooth.Step(distanceFromTrack / banks.bankWidth) * (1 - beyondEnd);
                double noise = ValueNoise(x * banks.noiseScale, z * banks.noiseScale, 0);
                height += w * (banks.bankHeight + noise * banks.noiseAmplitude);
            }

            // dalekie wydmy: wyrastają płynnie za skarpą (w bok) i za końcem świata (za rampą) — tor i skarpa bez zmian
            if (banks.farDuneHeight > 0)
            {
                double farWeight = Math.Max(FarWeight(distanceFromTrack - banks.bankWidth), beyondEnd);
                if (farWeight > 0) height += farWeight * FarDunes(x, z);
            }
            return (float)height;
        }

        double FarWeight(double beyond)
        {
            if (!(beyond > 0)) return 0; // także NaN/−∞ (brak końca świata)
            return banks.farDuneBlend > 0 ? Smooth.Step(beyond / banks.farDuneBlend) : 1.0;
        }

        /// <summary>Duże wydmy [0, farDuneHeight]: grzbiety (szum „ridged”) + łagodne pofałdowanie.</summary>
        double FarDunes(double x, double z)
        {
            double wave = Math.Max(1.0, banks.farDuneWavelength);
            double crest = 1.0 - Math.Abs(2.0 * ValueNoise(x / wave, z / (wave * 0.7), 1) - 1.0);
            double roll = ValueNoise(x / (wave * 0.4), z / (wave * 0.4), 2);
            return banks.farDuneHeight * (0.7 * crest + 0.3 * roll);
        }

        /// <summary>Gładki szum wartości w zakresie [0, 1] (<paramref name="channel"/> — niezależne warstwy).</summary>
        double ValueNoise(double x, double z, int channel)
        {
            int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
            double tx = Smooth.Step(x - x0), tz = Smooth.Step(z - z0);

            double a = Hash(x0, z0, channel), b = Hash(x0 + 1, z0, channel);
            double c = Hash(x0, z0 + 1, channel), d = Hash(x0 + 1, z0 + 1, channel);

            double ab = a + (b - a) * tx;
            double cd = c + (d - c) * tx;
            return ab + (cd - ab) * tz;
        }

        double Hash(int x, int z, int channel)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + seed * 1442695041 + channel * 951274213);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (double)0xFFFFFF;
            }
        }
    }
}
