using System;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Player
{
    /// <summary>Proste, przewidywalne profile terenu do testów modelu ruchu.</summary>
    internal class LinearProfile : IHeightProfile
    {
        readonly float slope;
        public LinearProfile(float slope) => this.slope = slope;
        public float Height(float z) => slope * z;
        public float Slope(float z) => slope;
        public float SecondDerivative(float z) => 0f;
    }

    /// <summary>h(z) = A·sin(2π z / λ)</summary>
    internal class SineProfile : IHeightProfile
    {
        readonly float amplitude, omega;
        public SineProfile(float amplitude, float wavelength)
        {
            this.amplitude = amplitude;
            omega = 2f * (float)Math.PI / wavelength;
        }
        public float Height(float z) => amplitude * (float)Math.Sin(omega * z);
        public float Slope(float z) => amplitude * omega * (float)Math.Cos(omega * z);
        public float SecondDerivative(float z) => -amplitude * omega * omega * (float)Math.Sin(omega * z);
    }

    /// <summary>Rampa w górę do z = end, potem płasko (załamanie jak na szczycie wielkiej góry).</summary>
    internal class RampThenFlatProfile : IHeightProfile
    {
        readonly float slope, end;
        public RampThenFlatProfile(float slope, float end) { this.slope = slope; this.end = end; }
        public float Height(float z) => slope * Math.Min(Math.Max(z, 0f), end);
        public float Slope(float z) => z > 0f && z < end ? slope : 0f;
        public float SecondDerivative(float z) => 0f;
    }

    /// <summary>Płaszczyzna h = sx·x + sz·z — m.in. zbocze opadające w bok.</summary>
    internal class TiltedField : ITerrainField
    {
        readonly float sx, sz;
        public TiltedField(float sx, float sz, float trackHalfWidth = 36f)
        {
            this.sx = sx; this.sz = sz; TrackHalfWidth = trackHalfWidth;
        }
        public float TrackHalfWidth { get; }
        public float Height(float x, float z) => sx * x + sz * z;
        public TerrainSample Sample(float x, float z) => new TerrainSample(Height(x, z), sx, sz);
    }
}
