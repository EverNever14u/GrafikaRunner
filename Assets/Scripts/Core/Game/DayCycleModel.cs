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

        /// <summary>0 = noc, 1 = dzień.</summary>
        public float Phase(float t)
        {
            if (s.sunriseDuration <= 0f) return t >= s.nightDuration ? 1f : 0f;
            return (float)Smooth.Step((t - s.nightDuration) / s.sunriseDuration);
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

    /// <summary>Planeta low poly (sfera z płaskimi ścianami) i płaski pierścień.</summary>
    public static class PlanetMeshBuilder
    {
        public static MeshData Build(float radius, int rings, int segments)
        {
            var b = new LowPolyBuilder();
            rings = Math.Max(2, rings);
            segments = Math.Max(3, segments);
            for (int r = 0; r < rings; r++)
            {
                float v0 = Mathf.PI * r / rings, v1 = Mathf.PI * (r + 1) / rings;
                for (int sIdx = 0; sIdx < segments; sIdx++)
                {
                    float u0 = 2f * Mathf.PI * sIdx / segments, u1 = 2f * Mathf.PI * (sIdx + 1) / segments;
                    Vector3 a = Point(radius, v0, u0), bb = Point(radius, v0, u1), c = Point(radius, v1, u1), d = Point(radius, v1, u0);
                    if (r == 0) b.FaceAwayFrom(Vector3.zero, a, c, d);
                    else if (r == rings - 1) b.FaceAwayFrom(Vector3.zero, a, bb, c);
                    else b.FaceAwayFrom(Vector3.zero, a, bb, c, d);
                }
            }
            return b.ToMeshData();
        }

        static Vector3 Point(float radius, float v, float u) =>
            new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)) * radius;

        /// <summary>Pierścień w płaszczyźnie XZ, widoczny z obu stron.</summary>
        public static MeshData Ring(float innerRadius, float outerRadius, int segments)
        {
            var b = new LowPolyBuilder();
            for (int i = 0; i < segments; i++)
            {
                float a0 = 2f * Mathf.PI * i / segments, a1 = 2f * Mathf.PI * (i + 1) / segments;
                var i0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * innerRadius;
                var i1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * innerRadius;
                var o0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * outerRadius;
                var o1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * outerRadius;
                b.Face(Vector3.up, i0, i1, o1, o0);
                b.Face(Vector3.down, i0, i1, o1, o0);
            }
            return b.ToMeshData();
        }
    }
}
