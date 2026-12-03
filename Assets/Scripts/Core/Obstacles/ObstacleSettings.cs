using System;
using UnityEngine;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>Skały (rozmieszczenie i rozmiar) oraz wymiary zderzeniowe statku.</summary>
    [Serializable]
    public class ObstacleSettings
    {
        [Header("Rozmieszczenie skał")]
        [Tooltip("Gęstość skał na początku trasy: liczba na 10 000 m² (przy mnożniku sekcji = 1).")]
        public float rocksPer10000m2Start = 4f;
        [Tooltip("Gęstość skał na końcu trasy — rośnie płynnie z postępem (im dalej, tym więcej skał).")]
        public float rocksPer10000m2End = 18f;
        [Tooltip("Kształt rampy trudności (skały, drony, crawlery): postęp^wykładnik. 1 = liniowo, 2 = łagodny początek i środek, ostra końcówka.")]
        [Min(0.1f)] public float difficultyExponent = 2f;
        public int attemptsPerRock = 30;
        [Tooltip("Pas bez przeszkód na starcie [m].")]
        public float startClearance = 50f;
        public float sectionDensityMin = 0.6f;
        public float sectionDensityMax = 1f;
        [Tooltip("Minimalny odstęp między skałami (brzeg–brzeg) [m].")]
        public float minSpacing = 5f;
        [Tooltip("Minimalna wolna szerokość obok przeszkód naziemnych — zawsze da się przejechać.")]
        public float minPassGap = 8f;
        [Tooltip("Skały nie stoją na stromych zboczach (|gradient| terenu).")]
        public float maxPlacementSlope = 0.35f;

        [Header("Rozmiar skał (mniej, ale szersze)")]
        [Tooltip("Półszerokość skały w poprzek toru [m].")]
        public float radiusMin = 2.5f;
        public float radiusMax = 6f;
        [Tooltip("Półdługość wzdłuż toru = półszerokość × współczynnik (< 1 → skały szersze niż dłuższe).")]
        public float radiusZFactorMin = 0.4f;
        public float radiusZFactorMax = 0.75f;
        [Tooltip("Wysokość skały [m].")]
        public float heightMin = 2.2f;
        public float heightMax = 4.5f;
        public int variantCount = 3;
        [Tooltip("Model skały jest o tyle większy od elipsy zderzenia (zderzenie mniejsze niż model — wybaczające otarcia).")]
        public float rockVisualScale = 1.35f;

        [Header("Zderzenie")]
        [Tooltip("Półszerokość zderzenia statku (w bok) [m] — unik musi zmieścić całą szerokość.")]
        public float shipRadius = 1.1f;
        [Tooltip("Wysokość spodu statku nad punktem kontaktu z terenem [m] (statek unosi się nad piaskiem).")]
        public float shipClearance = 0.65f;
        [Tooltip("Wysokość płytki zderzenia [m] — bardzo niska (zręcznościowo: otarcia o wierzch wybaczane). Płytka leży w połowie wysokości kadłuba.")]
        public float shipHeight = 0.2f;
        [Tooltip("Głębokość zderzenia statku (promień w przód/tył) [m] — bardzo płytka: otarcia nosem/tyłem wybaczane.")]
        public float shipDepth = 0.15f;

        public void Validate(float trackHalfWidth)
        {
            Require(rocksPer10000m2Start >= 0f && rocksPer10000m2End >= 0f && attemptsPerRock >= 1, "invalid rock density settings");
            Require(radiusMin > 0f && radiusMin <= radiusMax, "radiusMin must be in (0, radiusMax]");
            Require(radiusZFactorMin > 0f && radiusZFactorMin <= radiusZFactorMax, "invalid radiusZ factors");
            Require(heightMin > 0f && heightMin <= heightMax, "invalid rock heights");
            Require(variantCount >= 1, "variantCount must be >= 1");
            Require(sectionDensityMin <= sectionDensityMax, "invalid section density");
            Require(minSpacing >= 0f && startClearance >= 0f && maxPlacementSlope > 0f, "invalid placement settings");
            Require(shipRadius > 0f && shipClearance >= 0f && shipHeight > 0f, "invalid ship collision settings");
            Require(shipDepth > 0f && shipDepth <= shipRadius, "shipDepth must be in (0, shipRadius]");
            Require(minPassGap >= 2f * shipRadius + 0.5f, "minPassGap must leave room for the ship (≥ 2·shipRadius + 0.5)");
            Require(2f * radiusMax + minPassGap <= 2f * trackHalfWidth, "track is too narrow for the biggest rock plus minPassGap");
        }

        /// <summary>Rampa trudności: t^wykładnik (t przycięte do [0, 1]) — przy 2 połowa trasy to dopiero ćwierć przyrostu.</summary>
        public static float Ramp(float progress, float exponent)
        {
            float t = Math.Min(Math.Max(progress, 0f), 1f);
            return (float)Math.Pow(t, Math.Max(0.1f, exponent));
        }

        /// <summary>Gęstość skał dla postępu t ∈ [0, 1] wzdłuż strefy przeszkód.</summary>
        public float DensityAt(float progress)
        {
            float t = Math.Min(Math.Max(progress, 0f), 1f);
            return rocksPer10000m2Start + (rocksPer10000m2End - rocksPer10000m2Start) * Ramp(t, difficultyExponent);
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException($"{nameof(ObstacleSettings)}: {message}");
        }
    }
}
