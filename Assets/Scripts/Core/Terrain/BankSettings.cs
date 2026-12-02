using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>Parametry skarp po bokach pasa jazdy (czysto wizualne).</summary>
    [Serializable]
    public class BankSettings
    {
        public float bankWidth = 25f;
        public float bankHeight = 8f;
        public float noiseAmplitude = 3f;
        public float noiseScale = 0.08f;

        [UnityEngine.Header("Dalekie wydmy za skarpami (tylko wygląd)")]
        [UnityEngine.Tooltip("Wysokość dużych wydm po bokach świata [m] (0 = płaski płaskowyż za skarpą).")]
        public float farDuneHeight = 25f;
        [UnityEngine.Tooltip("Rozmiar (długość fali) dalekich wydm [m].")]
        public float farDuneWavelength = 150f;
        [UnityEngine.Tooltip("Na jakiej odległości za skarpą wydmy płynnie wyrastają [m].")]
        public float farDuneBlend = 80f;
    }
}
