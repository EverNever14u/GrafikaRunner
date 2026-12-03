using System;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>Ruch statku w jednym kroku: odcinek w poziomie, pionowy zakres kadłuba, promień i czas symulacji.</summary>
    public readonly struct ShipSweep
    {
        public readonly float X0, Z0, X1, Z1;
        /// <summary>Wysokość spodu statku.</summary>
        public readonly float BottomY;
        /// <summary>Wysokość kadłuba (od spodu do góry).</summary>
        public readonly float Height;
        /// <summary>Promień kadłuba w przód/tył (głębokość) — końce „paska” statku są zaokrąglone tym promieniem.</summary>
        public readonly float Radius;
        /// <summary>Półszerokość statku (w x) — ≥ <see cref="Radius"/>; statek = poziomy pasek o tej półszerokości.</summary>
        public readonly float HalfWidth;
        /// <summary>Czas symulacji [s] — dla przeszkód ruchomych.</summary>
        public readonly float Time;

        public float TopY => BottomY + Height;

        public ShipSweep(float x0, float z0, float x1, float z1, float bottomY, float height, float radius, float time,
            float halfWidth = 0f)
        {
            X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; BottomY = bottomY; Height = height; Radius = radius; Time = time;
            HalfWidth = Math.Max(halfWidth, radius);
        }
    }

    /// <summary>
    /// Przeszkoda na trasie. Przeszkody ruchome są deterministyczną funkcją czasu symulacji — powtarzalne i testowalne.
    /// Zakres <see cref="MinZ"/>–<see cref="MaxZ"/> jest stały (ruch odbywa się w x / y), więc można je indeksować po z.
    /// </summary>
    public interface IObstacle
    {
        float MinZ { get; }
        float MaxZ { get; }
        bool IsHit(in ShipSweep sweep);
    }

    internal static class Geometry
    {
        public static float DistanceSqToSegment(float px, float pz, float ax, float az, float bx, float bz)
        {
            float abx = bx - ax, abz = bz - az;
            float lengthSq = abx * abx + abz * abz;
            float t = lengthSq > 1e-12f ? ((px - ax) * abx + (pz - az) * abz) / lengthSq : 0f;
            t = Math.Min(Math.Max(t, 0f), 1f);
            float cx = ax + abx * t - px, cz = az + abz * t - pz;
            return cx * cx + cz * cz;
        }
    }
}
