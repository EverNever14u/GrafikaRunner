using System;
using UnityEngine;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Parametry toru. Wszystko, co zależy od szerokości toru, jest z niej wyprowadzane
    /// (szerokość grzbietów, gęstość wydm na powierzchnię), więc zmiana <see cref="trackHalfWidth"/>
    /// wystarcza, by zbudować np. 10× szerszy tor.
    /// </summary>
    [Serializable]
    public class DuneFieldSettings
    {
        [Header("Tor")]
        [Tooltip("Długość trasy [m] — jedyny parametr do zmiany długości gry (góra, strefy wydm i skał, rytm gęstości wynikają z niej).")]
        public float trackLength = 5000f;
        [Tooltip("Połowa szerokości pasa jazdy. Jedyny parametr do zmiany przy poszerzaniu toru.")]
        public float trackHalfWidth = 36f;
        public float startFlatLength = 40f;
        public float blendLength = 30f;

        [Header("Góra końcowa")]
        public float mountainLength = 150f;
        public float peakHeight = 60f;
        [UnityEngine.Tooltip("Za szczytem góra opada z powrotem do poziomu pustyni na tej długości [m] (dalej wydmy w tle).")]
        public float mountainBackLength = 90f;
        [Tooltip("Pas bez wydm tuż przed górą.")]
        public float mountainClearance = 40f;

        [Header("Nierówności (szum wielooktawowy)")]
        public float detailAmplitude = 1.6f;
        [Tooltip("Skala najniższej oktawy (1 / długość fali w metrach).")]
        public float detailScale = 0.02f;
        [Tooltip("Najdrobniejsza oktawa nie powinna mieć fali krótszej niż ~2 segmenty siatki (inaczej fizyka czuje nierówności, których nie widać).")]
        public int detailOctaves = 4;
        public float detailLacunarity = 2.2f;
        public float detailGain = 0.45f;

        [Header("Grzbiety (nieomijalne)")]
        [Tooltip("Wolna przerwa w z między kolejnymi grzbietami.")]
        public float ridgeGapMin = 70f;
        public float ridgeGapMax = 140f;
        public float ridgeFirstOffsetMin = 20f;
        public float ridgeFirstOffsetMax = 60f;
        public float ridgeHeightMin = 4f;
        public float ridgeHeightMax = 9f;
        [Tooltip("Względne wahania wysokości wzdłuż grzbietu (0.35 = ±35%).")]
        [Range(0f, 0.9f)] public float ridgeHeightVariation = 0.35f;
        public float ridgeWindwardMin = 35f;
        public float ridgeWindwardMax = 60f;
        public float ridgeSlipMin = 10f;
        public float ridgeSlipMax = 18f;
        [Tooltip("Maks. wygięcie grzbietu w z (nieregularne, z szumu).")]
        public float ridgeCurveMax = 8f;
        public float ridgeCurveWavelengthMin = 40f;
        public float ridgeCurveWavelengthMax = 90f;
        [Tooltip("O ile grzbiet wystaje poza pas jazdy (w skarpy).")]
        public float ridgeExtraHalfWidth = 60f;
        public float ridgeEdgeFade = 20f;

        [Header("Wydmy pojedyncze (omijalne)")]
        [Tooltip("Docelowa liczba wydm na 10 000 m² wolnego terenu (przy gęstości odcinka = 1).")]
        public float singlesPer10000m2 = 7f;
        [Tooltip("Gwarantowane minimum wydm na 10 000 m² wolnego terenu.")]
        public float singleMinPer10000m2 = 2.5f;
        [Tooltip("Ile prób losowania przypada na jedną docelową wydmę.")]
        public int attemptsPerSingle = 30;
        public float singleHalfWidthMin = 8f;
        public float singleHalfWidthMax = 18f;
        public float singleHeightMin = 3f;
        public float singleHeightMax = 10f;
        public float singleWindwardMin = 16f;
        public float singleWindwardMax = 30f;
        public float singleSlipMin = 8f;
        public float singleSlipMax = 14f;
        public float singleHornMax = 6f;
        [Tooltip("Nieregularność konturu wydmy (przesunięcie grzbietu w z).")]
        public float singleCurveMax = 2f;
        public float singleCurveWavelength = 14f;

        [Header("Reguły")]
        public float footprintGap = 4f;
        [Tooltip("Minimalna wolna szerokość obok wydm pojedynczych — zawsze da się je ominąć.")]
        public float minPassGap = 10f;
        [Tooltip("Rytm: tor dzielony na odcinki o losowej gęstości wydm.")]
        public float sectionLength = 150f;
        public float sectionDensityMin = 0.35f;
        public float sectionDensityMax = 1f;
        public float maxWindwardSlope = 0.6f;

        public float MountainStart => trackLength - mountainLength;
        public float DuneZoneEnd => MountainStart - mountainClearance;
        public float TrackWidth => 2f * trackHalfWidth;
        public float RidgeHalfWidth => trackHalfWidth + ridgeExtraHalfWidth;

        /// <summary>Rzuca <see cref="ArgumentException"/> z opisem pierwszego błędu w ustawieniach.</summary>
        public void Validate()
        {
            Require(trackLength > 0, "trackLength must be > 0");
            Require(trackHalfWidth > 0, "trackHalfWidth must be > 0");
            Require(startFlatLength >= 0, "startFlatLength must be >= 0");
            Require(blendLength > 0, "blendLength must be > 0");
            Require(mountainLength > 0 && peakHeight > 0, "mountainLength and peakHeight must be > 0");
            Require(startFlatLength + 2 * blendLength + mountainClearance <= MountainStart,
                "trackLength is too short for start, blend, clearance and mountain zones");

            Require(detailAmplitude >= 0 && detailScale > 0 && detailOctaves >= 1, "invalid detail noise settings");

            RequireRange(ridgeGapMin, ridgeGapMax, "ridgeGap");
            RequireRange(ridgeFirstOffsetMin, ridgeFirstOffsetMax, "ridgeFirstOffset");
            RequireRange(ridgeHeightMin, ridgeHeightMax, "ridgeHeight");
            RequireRange(ridgeWindwardMin, ridgeWindwardMax, "ridgeWindward");
            RequireRange(ridgeSlipMin, ridgeSlipMax, "ridgeSlip");
            RequireRange(ridgeCurveWavelengthMin, ridgeCurveWavelengthMax, "ridgeCurveWavelength");
            Require(ridgeHeightMin > 0 && ridgeWindwardMin > 0 && ridgeSlipMin > 0, "ridge sizes must be > 0");
            Require(ridgeHeightVariation >= 0 && ridgeHeightVariation < 1, "ridgeHeightVariation must be in [0, 1)");
            Require(ridgeCurveMax >= 0 && ridgeCurveWavelengthMin > 0, "invalid ridge curve settings");
            Require(ridgeEdgeFade > 0 && ridgeEdgeFade <= ridgeExtraHalfWidth,
                "ridgeEdgeFade must be in (0, ridgeExtraHalfWidth] so ridges cover the whole track");

            RequireRange(singleHalfWidthMin, singleHalfWidthMax, "singleHalfWidth");
            RequireRange(singleHeightMin, singleHeightMax, "singleHeight");
            RequireRange(singleWindwardMin, singleWindwardMax, "singleWindward");
            RequireRange(singleSlipMin, singleSlipMax, "singleSlip");
            Require(singleHalfWidthMin > 0 && singleHeightMin > 0 && singleWindwardMin > 0 && singleSlipMin > 0,
                "single dune sizes must be > 0");
            Require(singlesPer10000m2 >= 0 && singleMinPer10000m2 >= 0 && attemptsPerSingle >= 1,
                "invalid single dune density settings");
            Require(singleCurveMax >= 0 && (singleCurveMax == 0 || singleCurveWavelength > 0),
                "invalid single dune curve settings");
            Require(2 * singleHalfWidthMax + minPassGap <= TrackWidth,
                "track is too narrow: the widest single dune plus minPassGap must fit inside it");

            Require(footprintGap >= 0 && minPassGap >= 0, "gaps must be >= 0");
            Require(sectionLength > 0, "sectionLength must be > 0");
            RequireRange(sectionDensityMin, sectionDensityMax, "sectionDensity");
            Require(maxWindwardSlope > 0, "maxWindwardSlope must be > 0");
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException($"{nameof(DuneFieldSettings)}: {message}");
        }

        static void RequireRange(float min, float max, string name) =>
            Require(min <= max, $"{name}Min must be <= {name}Max");
    }
}
