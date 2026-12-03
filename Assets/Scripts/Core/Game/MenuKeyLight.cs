using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Światło statku w menu (ciepłe, z boku i od tyłu — obrysowuje sylwetkę w nocy): pełne na ekranie startowym,
    /// po starcie płynnie gaśnie w czasie przejazdu kamery, w trakcie gry wyłączone.
    /// </summary>
    public static class MenuKeyLight
    {
        public static float Intensity(float full, bool inMenu, float secondsSinceStart, float fadeTime)
        {
            if (inMenu) return full;
            if (fadeTime <= 0f) return 0f;
            float t = Mathf.Clamp01(secondsSinceStart / fadeTime);
            return full * (1f - Mathf.SmoothStep(0f, 1f, t));
        }
    }
}
