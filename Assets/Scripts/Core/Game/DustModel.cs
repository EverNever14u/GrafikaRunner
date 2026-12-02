using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Kolor pyłu = kolor piasku oświetlony tym samym światłem co teren (otoczenie + słońce/księżyc zależnie od wysokości nad
    /// horyzontem), liczony w przestrzeni liniowej jak oświetlenie Unity. Dzięki temu pył w nocy jest ciemny, o wschodzie ciepły,
    /// w dzień jasny — zawsze w odcieniu piasku, mimo nieoświetlonego shadera cząsteczek.
    /// </summary>
    public static class DustModel
    {
        /// <summary>Światło kierunkowe: kolor (sRGB), jasność, kierunek promieni (Light.transform.forward).</summary>
        public readonly struct Light
        {
            public readonly Color Color;
            public readonly float Intensity;
            public readonly Vector3 Direction;

            public Light(Color color, float intensity, Vector3 direction)
            {
                Color = color;
                Intensity = intensity;
                Direction = direction;
            }
        }

        /// <summary>Kolor (sRGB, 0–1) piasku o barwie <paramref name="sand"/> na płaskim gruncie przy podanym oświetleniu.</summary>
        public static Color LitColor(Color sand, Color ambient, IEnumerable<Light> lights)
        {
            Color albedo = sand.linear;
            Color light = ambient.linear;
            if (lights != null)
                foreach (var l in lights)
                {
                    float facing = Math.Max(0f, -l.Direction.normalized.y); // grunt patrzy w górę: N·L
                    if (facing <= 0f || l.Intensity <= 0f) continue;
                    light += l.Color.linear * (l.Intensity * facing);
                }

            var lit = new Color(albedo.r * light.r, albedo.g * light.g, albedo.b * light.b).gamma;
            return new Color(Mathf.Clamp01(lit.r), Mathf.Clamp01(lit.g), Mathf.Clamp01(lit.b), 1f);
        }
    }
}
