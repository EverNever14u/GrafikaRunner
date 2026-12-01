using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>Parametry profilu trasy: płaski start → wydmy → wielka góra (rampa startowa).</summary>
    [Serializable]
    public class DuneSettings
    {
        public float trackLength = 1000f;
        public float startFlatLength = 30f;
        public float blendLength = 40f;
        public float mountainLength = 150f;
        public float peakHeight = 60f;
        public int waveCount = 3;
        public float minWavelength = 30f;
        public float maxWavelength = 80f;
        public float maxDuneSlope = 0.7f;
        public float minAmplitudeFactor = 0.5f;
    }
}
