using System;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Noc → wschód słońca jako funkcja czasu jazdy: wysokość, kolor i jasność słońca, światło otoczenia, mgła, niebo, gwiazdy.
    /// Gładkie przejście (smootherstep); słońce wschodzi przed statkiem — „epicki moment”.
    /// </summary>
    public readonly struct DayCycleModel
    {
        readonly VisualSettings s;

        public DayCycleModel(VisualSettings settings)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Kiedy zaczyna się wschód. Z <see cref="VisualSettings.sunHorizonTime"/> (drop w muzyce) liczone wstecz tak, żeby
        /// środek słońca stanął na horyzoncie (wysokość 0°) dokładnie w tej sekundzie; bez niego — <see cref="VisualSettings.nightDuration"/>.
        /// </summary>
        float SunriseStart
        {
            get
            {
                if (s.sunHorizonTime <= 0f || s.sunriseDuration <= 0f) return s.nightDuration;
                return s.sunHorizonTime - HorizonPhaseU() * s.sunriseDuration;
            }
        }

        /// <summary>Moment (sekunda jazdy), w którym środek słońca jest na horyzoncie.</summary>
        public float SunHorizonTime => s.sunHorizonTime > 0f ? s.sunHorizonTime : s.nightDuration + HorizonPhaseU() * s.sunriseDuration;

        /// <summary>Postęp wschodu u ∈ [0, 1], przy którym Lerp(pitchNight, pitchDay, S(u)) = 0 — odwrotność smootherstepu (bisekcja).</summary>
        float HorizonPhaseU()
        {
            float span = s.sunPitchDay - s.sunPitchNight;
            if (Mathf.Abs(span) < 1e-5f) return 0f;
            double target = Mathf.Clamp01(-s.sunPitchNight / span);
            double lo = 0, hi = 1;
            for (int i = 0; i < 40; i++)
            {
                double mid = 0.5 * (lo + hi);
                if (Smooth.Step(mid) < target) lo = mid; else hi = mid;
            }
            return (float)(0.5 * (lo + hi));
        }

        /// <summary>0 = noc, 1 = dzień.</summary>
        public float Phase(float t)
        {
            float start = SunriseStart;
            if (s.sunriseDuration <= 0f) return t >= start ? 1f : 0f;
            return (float)Smooth.Step((t - start) / s.sunriseDuration);
        }

        /// <summary>
        /// Koniec mgły w danej chwili: na co dzień <see cref="VisualSettings.fogEnd"/> (rzadka mgła), przed wschodem gęstnieje do
        /// <see cref="VisualSettings.fogSunriseEnd"/> — najgęstsza, gdy słońce staje na horyzoncie — i rozwiewa się po nim.
        /// </summary>
        public float FogEnd(float t) => Mathf.Min(SunriseFogEnd(t), WindFogEnd(t));

        float SunriseFogEnd(float t)
        {
            float thick = s.fogSunriseEnd;
            if (thick <= 0f || thick >= s.fogEnd) return s.fogEnd;
            float h = SunHorizonTime, amount;
            if (t <= h) amount = s.fogSunriseBuild > 0f ? (float)Smooth.Step(1f - (h - t) / s.fogSunriseBuild) : (t >= h ? 1f : 0f);
            else amount = s.fogSunriseClear > 0f ? (float)Smooth.Step(1f - (t - h) / s.fogSunriseClear) : 0f;
            return Mathf.Lerp(s.fogEnd, thick, amount);
        }

        /// <summary>
        /// Mgła w czasie wiatru (2. drop): od początku okna gęstnieje przez <see cref="VisualSettings.fogWindBuild"/> s do
        /// <see cref="VisualSettings.fogWindEnd"/>, trzyma się do końca wiatru i rozwiewa przez <see cref="VisualSettings.fogWindClear"/> s.
        /// </summary>
        float WindFogEnd(float t)
        {
            float thick = s.fogWindEnd;
            if (thick <= 0f || thick >= s.fogEnd || s.windEnd <= s.windStart || t < s.windStart) return s.fogEnd;
            float amount;
            if (t <= s.windEnd) amount = s.fogWindBuild > 0f ? (float)Smooth.Step((t - s.windStart) / s.fogWindBuild) : 1f;
            else amount = s.fogWindClear > 0f ? (float)Smooth.Step(1f - (t - s.windEnd) / s.fogWindClear) : 0f;
            return Mathf.Lerp(s.fogEnd, thick, amount);
        }

        public float SunPitch(float t) => Mathf.Lerp(s.sunPitchNight, s.sunPitchDay, Phase(t));

        public Quaternion SunRotation(float t) => Quaternion.Euler(SunPitch(t), s.sunYaw, 0f);

        public float SunIntensity(float t) => Mathf.Lerp(s.sunIntensityNight, s.sunIntensityDay, Phase(t));

        public Color SunColor(float t)
        {
            float p = Phase(t);
            if (p <= 0.15f) return Color.Lerp(s.sunColorNight, s.sunColorSunrise, p / 0.15f);
            if (p <= 0.45f) return Color.Lerp(s.sunColorSunrise, s.sunColorGolden, (p - 0.15f) / 0.3f);
            return Color.Lerp(s.sunColorGolden, s.sunColorDay, (p - 0.45f) / 0.55f);
        }

        public Color Ambient(float t) => Color.Lerp(s.ambientNight, s.ambientDay, Phase(t));

        /// <summary>Faza, w której wschód jest najbardziej kolorowy (ta sama co pomarańczowe słońce).</summary>
        const float SunrisePeak = 0.15f;

        /// <summary>Noc → wschód (szczyt barw) → dzień.</summary>
        Color ThreeKey(float t, Color night, Color sunrise, Color day)
        {
            float p = Phase(t);
            return p <= SunrisePeak
                ? Color.Lerp(night, sunrise, p / SunrisePeak)
                : Color.Lerp(sunrise, day, (p - SunrisePeak) / (1f - SunrisePeak));
        }

        public Color SkyZenith(float t) => ThreeKey(t, s.skyZenithNight, s.skyZenithSunrise, s.skyZenithDay);

        public Color SkyHorizon(float t) => ThreeKey(t, s.skyHorizonNight, s.skyHorizonSunrise, s.skyHorizonDay);

        /// <summary>Mgła ma kolor horyzontu — dalekie obiekty rozpływają się w niebie zamiast odcinać się od niego.</summary>
        public Color FogColor(float t) => SkyHorizon(t);

        /// <summary>Kolor tarczy słońca na niebie (HDR — jaśniejszy niż biel, łapie bloom).</summary>
        public Color SunDiscColor(float t)
        {
            Color c = SunColor(t) * s.sunDiscIntensity;
            c.a = 1f;
            return c;
        }

        /// <summary>Jasność księżyca: pełna w nocy, gaśnie w pierwszej połowie wschodu.</summary>
        public float MoonIntensity(float t) => s.moonIntensity * StarsAlpha(t);

        public Quaternion MoonRotation => Quaternion.Euler(s.moonPitch, s.moonYaw, 0f);

        /// <summary>Gwiazdy gasną w pierwszej połowie wschodu.</summary>
        public float StarsAlpha(float t) => 1f - (float)Smooth.Step(Phase(t) / 0.5f);
    }

    /// <summary>Efekty statku: pył spod statku i wykrycie teleportu (czyszczenie smug silników).</summary>
    public static class ShipEffectsModel
    {
        public static float DustRate(float speed, float heightAboveGround, VisualSettings s)
        {
            if (s.dustMaxHeight <= 0f || s.dustFullSpeed <= 0f) return 0f;
            float speedFactor = Mathf.Clamp01(speed / s.dustFullSpeed);
            float heightFactor = Mathf.Clamp01(1f - heightAboveGround / s.dustMaxHeight);
            return s.dustPerSecondAtFullSpeed * speedFactor * heightFactor;
        }

        /// <summary>Skok w bok większy niż możliwy przy zwykłym skręcie = teleport (smugi trzeba wyczyścić, inaczej rysują linię przez ekran).</summary>
        public static bool IsTeleport(float previousX, float x, float dt, float maxLateralSpeed) =>
            Math.Abs(x - previousX) > Math.Max(1f, 2f * maxLateralSpeed * dt);
    }
}
