using System;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Mgła liniowa Unity (RenderSettings, kolor = horyzont nieba): od <c>fogStart</c> do <c>fogEnd</c>, dalej obiekty mają
    /// kolor nieba przy horyzoncie. Stąd też zasięg streamingu terenu i przeszkód — dalej i tak nic nie widać.
    /// </summary>
    public static class FogModel
    {
        /// <summary>Ile mgły (0–1) w odległości <paramref name="distance"/> — jak liniowa mgła Unity.</summary>
        public static float Amount(float distance, float start, float end)
        {
            if (end <= start) return distance >= end ? 1f : 0f;
            return Math.Min(1f, Math.Max(0f, (distance - start) / (end - start)));
        }

        /// <summary>Jak daleko cokolwiek widać: dalej mgła zakrywa wszystko (kolor nieba przy horyzoncie).</summary>
        public static float VisibleDistance(VisualSettings s) => Math.Max(s.fogStart, s.fogEnd);

        /// <summary>
        /// Jak daleko budować teren i przeszkody: zasięg mgły + dodatkowy dystans z inspektora (0 = dokładnie do końca mgły).
        /// Nigdy bliżej niż koniec mgły — obiekty nie mogą pojawiać się w widocznym zasięgu.
        /// </summary>
        public static float StreamingDistance(float visibleDistance, float extraBeyondFog) =>
            visibleDistance + Math.Max(0f, extraBeyondFog);
    }
}
