using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>Parametry toru v2: szeroki pas, wydmy pojedyncze i grzbiety, góra końcowa.</summary>
    [Serializable]
    public class DuneFieldSettings
    {
        [UnityEngine.Header("Tor")]
        public float trackLength = 1000f;
        public float trackHalfWidth = 36f;
        public float startFlatLength = 40f;
        public float blendLength = 30f;

        [UnityEngine.Header("Góra końcowa")]
        public float mountainLength = 150f;
        public float peakHeight = 60f;
        [UnityEngine.Tooltip("Pas bez wydm tuż przed górą.")]
        public float mountainClearance = 40f;

        [UnityEngine.Header("Szum bazowy (nieregularność)")]
        public float baseNoiseAmplitude = 1.2f;
        public float baseNoiseScale = 0.03f;

        [UnityEngine.Header("Grzbiety (nieomijalne)")]
        [UnityEngine.Tooltip("Wolna przerwa w z między kolejnymi grzbietami.")]
        public float ridgeGapMin = 70f;
        public float ridgeGapMax = 140f;
        public float ridgeFirstOffsetMin = 20f;
        public float ridgeFirstOffsetMax = 60f;
        public float ridgeHeightMin = 4f;
        public float ridgeHeightMax = 9f;
        public float ridgeWindwardMin = 35f;
        public float ridgeWindwardMax = 60f;
        public float ridgeSlipMin = 10f;
        public float ridgeSlipMax = 18f;
        public float ridgeCurveMax = 8f;
        public float ridgeCurveWavelengthMin = 50f;
        public float ridgeCurveWavelengthMax = 110f;
        [UnityEngine.Tooltip("O ile grzbiet wystaje poza pas jazdy (w skarpy).")]
        public float ridgeExtraHalfWidth = 60f;
        public float ridgeEdgeFade = 20f;

        [UnityEngine.Header("Wydmy pojedyncze (omijalne)")]
        [UnityEngine.Tooltip("Docelowa liczba wydm pojedynczych na 100 m wolnego terenu (przy gęstości odcinka = 1).")]
        public float singlesPer100m = 5f;
        [UnityEngine.Tooltip("Ile prób losowania przypada na jedną docelową wydmę.")]
        public int attemptsPerSingle = 30;
        [UnityEngine.Tooltip("Gwarantowane minimum wydm pojedynczych na trasie (dodatkowe próby, jeśli rytm wylosował za mało).")]
        public int singleMinCount = 8;
        public int singleExtraAttempts = 300;
        public float singleHalfWidthMin = 8f;
        public float singleHalfWidthMax = 18f;
        public float singleHeightMin = 3f;
        public float singleHeightMax = 10f;
        public float singleWindwardMin = 16f;
        public float singleWindwardMax = 30f;
        public float singleSlipMin = 8f;
        public float singleSlipMax = 14f;
        public float singleHornMax = 6f;

        [UnityEngine.Header("Reguły")]
        public float footprintGap = 4f;
        [UnityEngine.Tooltip("Minimalna wolna szerokość obok wydm pojedynczych — zawsze da się je ominąć.")]
        public float minPassGap = 10f;
        [UnityEngine.Tooltip("Rytm: tor dzielony na odcinki o losowej gęstości wydm.")]
        public float sectionLength = 150f;
        public float sectionDensityMin = 0.35f;
        public float sectionDensityMax = 1f;
        public float maxWindwardSlope = 0.6f;

        public float MountainStart => trackLength - mountainLength;
        public float DuneZoneEnd => MountainStart - mountainClearance;
    }
}
