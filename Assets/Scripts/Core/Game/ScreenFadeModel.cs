using System;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Przejście przez czerń (np. po rozbiciu do ekranu startowego): przezroczystość czarnej zasłony od bieżącej wartości
    /// do docelowej w zadanym czasie, łagodnie na początku i na końcu (smoothstep). 0 = nic nie zasłania, 1 = czarny ekran.
    /// </summary>
    public class ScreenFadeModel
    {
        float from, to, duration, elapsed;

        public float Alpha { get; private set; }
        public float Target => to;
        public bool IsFading => elapsed < duration;

        public ScreenFadeModel(float alpha)
        {
            Alpha = from = to = Clamp01(alpha);
        }

        /// <summary>Zaczyna przejście od bieżącej wartości (bez skoku, także gdy poprzednie się nie skończyło).</summary>
        public void Begin(float target, float seconds)
        {
            from = Alpha;
            to = Clamp01(target);
            duration = Math.Max(0f, seconds);
            elapsed = 0f;
            if (duration <= 0f) Alpha = to;
        }

        public void Tick(float dt)
        {
            if (!IsFading || dt <= 0f) return;
            elapsed = Math.Min(duration, elapsed + dt);
            float t = elapsed / duration;
            float eased = t * t * (3f - 2f * t);
            Alpha = from + (to - from) * eased;
        }

        static float Clamp01(float v) => Math.Min(Math.Max(v, 0f), 1f);
    }
}
