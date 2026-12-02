using System;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Przewijanie napisów końcowych: tekst wjeżdża od dołu ekranu ze stałą prędkością i zatrzymuje się, gdy ostatnia linia
    /// („Dziękujemy za grę!”) dojedzie do środka ekranu. Współrzędne: dolna krawędź tekstu względem dołu ekranu [px].
    /// </summary>
    public readonly struct CreditsRoll
    {
        public readonly float ContentHeight;
        public readonly float ViewHeight;
        public readonly float Speed;

        public CreditsRoll(float contentHeight, float viewHeight, float speed)
        {
            ContentHeight = Math.Max(0f, contentHeight);
            ViewHeight = Math.Max(0f, viewHeight);
            Speed = Math.Max(1e-3f, speed);
        }

        /// <summary>Czas do zatrzymania napisów [s].</summary>
        public float Duration => (ContentHeight + 0.5f * ViewHeight) / Speed;

        /// <summary>Dolna krawędź tekstu nad dołem ekranu (na starcie cały tekst jest pod ekranem).</summary>
        public float BottomAt(float t) => Math.Min(-ContentHeight + Speed * Math.Max(0f, t), 0.5f * ViewHeight);

        public bool IsFinished(float t) => t >= Duration;
    }
}
