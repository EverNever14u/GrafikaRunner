using System;
using ToTheStars.Core.Player;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Tempo trasy: prędkość docelowa w danym miejscu (rośnie liniowo od startu do końca, jak w <see cref="ProgressiveSpeed"/>).
    /// Gracz odczuwa odstępy w sekundach, nie w metrach — generatory mnożą odstępy z presetu (podane dla prędkości startowej)
    /// przez <see cref="Scale"/>, a gęstości przez 1 / <see cref="Scale"/>, więc czas na reakcję nie kurczy się z prędkością.
    /// </summary>
    public sealed class TrackPace
    {
        public readonly float SpeedAtStart;
        public readonly float SpeedAtEnd;
        public readonly float TrackLength;

        /// <summary>Stałe tempo — odstępy w metrach jak w presecie (testy, stare układy).</summary>
        public static readonly TrackPace Constant = new TrackPace(1f, 1f, 1f);

        public TrackPace(float speedAtStart, float speedAtEnd, float trackLength)
        {
            SpeedAtStart = Math.Max(1e-3f, speedAtStart);
            SpeedAtEnd = Math.Max(1e-3f, speedAtEnd);
            TrackLength = Math.Max(1e-3f, trackLength);
        }

        public static TrackPace From(ProgressionSettings progression, float trackLength) =>
            progression == null ? Constant : new TrackPace(progression.speedAtStart, progression.speedAtEnd, trackLength);

        public float SpeedAt(float z)
        {
            float t = Math.Min(Math.Max(z / TrackLength, 0f), 1f);
            return SpeedAtStart + (SpeedAtEnd - SpeedAtStart) * t;
        }

        /// <summary>Ile razy odstępy w tym miejscu są większe niż na starcie (prędkość / prędkość startowa).</summary>
        public float Scale(float z) => SpeedAt(z) / SpeedAtStart;

        /// <summary>Droga przebyta w danym czasie reakcji w tym miejscu trasy [m].</summary>
        public float Distance(float z, float seconds) => SpeedAt(z) * seconds;
    }
}
