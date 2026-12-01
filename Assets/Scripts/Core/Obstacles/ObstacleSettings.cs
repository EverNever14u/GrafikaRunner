using System;
using UnityEngine;

namespace ToTheStars.Core.Obstacles
{
    [Serializable]
    public class ObstacleSettings
    {
        [Header("Rozmieszczenie skał")]
        [Tooltip("Gęstość skał na początku trasy: liczba na 10 000 m² (przy gęstości odcinka = 1).")]
        public float rocksPer10000m2Start = 4f;
        [Tooltip("Gęstość skał na końcu trasy — rośnie płynnie z postępem (im dalej, tym więcej skał).")]
        public float rocksPer10000m2End = 16f;
        public int attemptsPerRock = 30;
        [Tooltip("Pas bez skał na starcie [m].")]
        public float startClearance = 80f;
        public float sectionLength = 150f;
        public float sectionDensityMin = 0.4f;
        public float sectionDensityMax = 1f;
        [Tooltip("Minimalny odstęp między skałami (brzeg–brzeg) [m].")]
        public float minSpacing = 5f;
        [Tooltip("Minimalna wolna szerokość obok skał — zawsze da się przejechać.")]
        public float minPassGap = 8f;
        [Tooltip("Skały nie stoją na stromych zboczach (|gradient| terenu).")]
        public float maxPlacementSlope = 0.35f;

        [Header("Rozmiar skał")]
        public float radiusMin = 1.4f;
        public float radiusMax = 3.2f;
        [Tooltip("Wysokość = promień × współczynnik.")]
        public float heightFactorMin = 0.9f;
        public float heightFactorMax = 1.8f;
        public int variantCount = 3;

        [Header("Zderzenie")]
        [Tooltip("Promień zderzenia statku w poziomie [m].")]
        public float shipRadius = 1.1f;
        [Tooltip("Wysokość spodu statku nad punktem kontaktu z terenem [m] (statek unosi się nad piaskiem).")]
        public float shipClearance = 0.3f;

        public void Validate(float trackHalfWidth)
        {
            Require(rocksPer10000m2Start >= 0f && rocksPer10000m2End >= 0f && attemptsPerRock >= 1, "invalid rock density settings");
            Require(radiusMin > 0f && radiusMin <= radiusMax, "radiusMin must be in (0, radiusMax]");
            Require(heightFactorMin > 0f && heightFactorMin <= heightFactorMax, "invalid height factors");
            Require(variantCount >= 1, "variantCount must be >= 1");
            Require(sectionLength > 0f && sectionDensityMin <= sectionDensityMax, "invalid section settings");
            Require(minSpacing >= 0f && startClearance >= 0f && maxPlacementSlope > 0f, "invalid placement settings");
            Require(shipRadius > 0f && shipClearance >= 0f, "invalid ship collision settings");
            Require(minPassGap >= 2f * shipRadius + 0.5f, "minPassGap must leave room for the ship (≥ 2·shipRadius + 0.5)");
            Require(2f * radiusMax + minPassGap <= 2f * trackHalfWidth, "track is too narrow for the biggest rock plus minPassGap");
        }

        /// <summary>Gęstość skał dla postępu t ∈ [0, 1] wzdłuż strefy skał.</summary>
        public float DensityAt(float progress)
        {
            float t = Math.Min(Math.Max(progress, 0f), 1f);
            return rocksPer10000m2Start + (rocksPer10000m2End - rocksPer10000m2Start) * t;
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException($"{nameof(ObstacleSettings)}: {message}");
        }
    }
}
