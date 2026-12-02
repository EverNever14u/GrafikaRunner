using System;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Dron unoszący się nad trasą (zwykle nad grzbietem wydmy, na wysokości skoku): kula, która dryfuje w x i lekko w y.
    /// Statek jadący po ziemi przelatuje pod nim; w locie trzeba zanurkować.
    /// </summary>
    public readonly struct DroneSpec : IObstacle
    {
        public readonly float Z;
        public readonly float CenterX;
        /// <summary>Wysokość środka (absolutna) przy zerowym dryfie.</summary>
        public readonly float BaseAltitude;
        public readonly float DriftX;
        public readonly float DriftY;
        public readonly float Period;
        public readonly float Phase;
        public readonly float Radius;

        public float MinZ => Z - Radius;
        public float MaxZ => Z + Radius;

        public DroneSpec(float z, float centerX, float baseAltitude, float driftX, float driftY, float period, float phase, float radius)
        {
            Z = z; CenterX = centerX; BaseAltitude = baseAltitude; DriftX = driftX; DriftY = driftY;
            Period = period; Phase = phase; Radius = radius;
        }

        float Omega => Period > 0f ? 2f * (float)Math.PI / Period : 0f;

        public float XAt(float time) => CenterX + DriftX * (float)Math.Sin(Omega * time + Phase);

        public float YAt(float time) => BaseAltitude + DriftY * (float)Math.Sin(2f * Omega * time + Phase);

        /// <summary>Najniższy punkt drona w dowolnej chwili.</summary>
        public float LowestY => BaseAltitude - DriftY - Radius;

        public bool IsHit(in ShipSweep s)
        {
            float y = YAt(s.Time);
            if (y - Radius >= s.TopY || y + Radius <= s.BottomY) return false;
            float reach = Radius + s.Radius;
            return Geometry.DistanceSqToSegment(XAt(s.Time), Z, s.X0, s.Z0, s.X1, s.Z1) < reach * reach;
        }
    }
}
