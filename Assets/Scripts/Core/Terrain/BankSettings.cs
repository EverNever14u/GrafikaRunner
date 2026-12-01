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
    }
}
