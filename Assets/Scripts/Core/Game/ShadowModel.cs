using System;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Cienie słońca: sięgają tak daleko jak mgła (długie cienie wydm przy niskim słońcu nie urywają się przed statkiem,
    /// a dalej i tak wszystko jest we mgle), z limitem dla wydajności. Kaskady liczone w metrach — najostrzejsza zawsze
    /// obejmuje okolicę statku, niezależnie od zasięgu.
    /// </summary>
    public static class ShadowModel
    {
        /// <summary>Najmniejszy zasięg cieni [m].</summary>
        public const float MinDistance = 40f;

        /// <summary>Domyślny zasięg pierwszej (najostrzejszej) kaskady [m].</summary>
        public const float FirstCascadeMetres = 40f;

        /// <summary>Pierwsza kaskada nie zabiera więcej niż tyle zasięgu cieni (reszta kaskad musi mieć miejsce).</summary>
        const float MaxFirstShare = 0.4f;

        public static float Distance(VisualSettings s)
        {
            float max = Math.Max(MinDistance, s.shadowMaxDistance);
            return Math.Min(max, Math.Max(MinDistance, FogModel.VisibleDistance(s)));
        }

        /// <summary>Granice 4 kaskad jako ułamki zasięgu cieni (rosnące, &lt; 1).</summary>
        public static Vector3 CascadeSplits(float distance, float firstMetres = FirstCascadeMetres)
        {
            float d = Math.Max(1f, distance);
            float first = Math.Min(Math.Max(1f, firstMetres) / d, MaxFirstShare);
            return new Vector3(first, first + (1f - first) * 0.25f, first + (1f - first) * 0.55f);
        }
    }
}
