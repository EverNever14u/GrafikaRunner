using System;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Dron unoszący się nad trasą (zwykle za grzbietem wydmy), dryfujący w x i lekko w y.
    /// Pod dronem na linie wisi długi blok: strefa zderzenia to pionowa kolumna od spodu bloku
    /// (<see cref="BottomY"/>) po szczyt drona (<see cref="TopY"/>). Statek jadący nisko przelatuje pod blokiem,
    /// ale przeskoczyć nad dronem się nie da — trzeba zanurkować albo ominąć go w bok.
    /// Bez kolumny (<see cref="ColumnHeight"/> ≤ 2·promień) dron jest kulą o środku na <see cref="YAt"/>.
    /// </summary>
    public readonly struct DroneSpec : IObstacle
    {
        public readonly float Z;
        public readonly float CenterX;
        /// <summary>Wysokość (absolutna), na której spód kolumny leży o promień niżej: spód = BaseAltitude − Radius.</summary>
        public readonly float BaseAltitude;
        public readonly float DriftX;
        public readonly float DriftY;
        public readonly float Period;
        public readonly float Phase;
        public readonly float Radius;
        /// <summary>Wysokość kolumny zderzenia: blok + lina + dron [m] (co najmniej 2·promień).</summary>
        public readonly float ColumnHeight;

        public float MinZ => Z - Radius;
        public float MaxZ => Z + Radius;

        public DroneSpec(float z, float centerX, float baseAltitude, float driftX, float driftY, float period, float phase,
            float radius, float columnHeight = 0f)
        {
            Z = z; CenterX = centerX; BaseAltitude = baseAltitude; DriftX = driftX; DriftY = driftY;
            Period = period; Phase = phase; Radius = radius; ColumnHeight = Math.Max(2f * radius, columnHeight);
        }

        float Omega => Period > 0f ? 2f * (float)Math.PI / Period : 0f;

        public float XAt(float time) => CenterX + DriftX * (float)Math.Sin(Omega * time + Phase);

        public float YAt(float time) => BaseAltitude + DriftY * (float)Math.Sin(2f * Omega * time + Phase);

        /// <summary>Spód kolumny (spód wiszącego bloku) w danej chwili.</summary>
        public float BottomY(float time) => YAt(time) - Radius;

        /// <summary>Szczyt kolumny (wierzch drona) w danej chwili.</summary>
        public float TopY(float time) => BottomY(time) + ColumnHeight;

        /// <summary>Najniższy punkt drona w dowolnej chwili.</summary>
        public float LowestY => BaseAltitude - DriftY - Radius;

        public bool IsHit(in ShipSweep s)
        {
            float bottom = BottomY(s.Time);
            if (s.BottomY + s.Height <= bottom || s.BottomY >= bottom + ColumnHeight) return false;
            float reach = Radius + s.Radius;
            return Geometry.DistanceSqToSegment(XAt(s.Time), Z, s.X0, s.Z0, s.X1, s.Z1) < reach * reach;
        }
    }
}
