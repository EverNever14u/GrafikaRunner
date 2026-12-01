using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>Parametry skarp po bokach trasy (czysto wizualne — poza pasem jazdy).</summary>
    [Serializable]
    public class BankSettings
    {
        public float trackHalfWidth = 12f;
        public float bankWidth = 25f;
        public float bankHeight = 8f;
        public float noiseAmplitude = 3f;
        public float noiseScale = 0.08f;
    }
}
