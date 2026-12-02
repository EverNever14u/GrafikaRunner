using System;
using UnityEngine;

namespace ToTheStars.Core.Player
{
    [Serializable]
    public class MotionSettings
    {
        [Header("Grawitacja i nurkowanie")]
        public float gravity = 20f;
        [Tooltip("Nurkowanie (kliknięcie w powietrzu, trwa do lądowania): mnożnik grawitacji.")]
        public float diveGravityMultiplier = 4f;

        [Header("Dash w bok (teleport)")]
        [Tooltip("Dystans teleportu w bok [m] — statek przenosi się natychmiast (przeszkody po drodze nie mają znaczenia, liczy się miejsce docelowe).")]
        public float dashDistance = 6.6f;
        [Tooltip("Czas od teleportu do możliwości kolejnego [s].")]
        public float dashCooldown = 3f;

        [Header("Prędkość")]
        public float linearDrag = 0.02f;
        [Tooltip("Opór kwadratowy — wyznacza prędkość graniczną przy boostach.")]
        public float quadraticDrag = 0.0015f;
        public float startSpeed = 20f;
        public float minForwardSpeed = 6f;
        public float maxSpeed = 120f;

        [Header("Ruch boczny (bezwładność)")]
        public float lateralAcceleration = 60f;
        [Tooltip("Wygaszanie prędkości bocznej [1/s]. Maks. prędkość boczna ≈ lateralAcceleration / lateralDamping.")]
        public float lateralDamping = 4f;
        public float maxLateralSpeed = 16f;
        [Tooltip("Powyżej tej prędkości do przodu skręt przyspiesza proporcjonalnie (szybciej lecisz → szybciej skręcasz) [m/s].")]
        public float lateralReferenceSpeed = 25f;
        [Tooltip("Maksymalny mnożnik przyspieszenia i prędkości bocznej przy dużej prędkości.")]
        public float lateralMaxMultiplier = 2.2f;
        [Tooltip("Jak mocno boczne nachylenie spycha statek (0 = wcale, 1 = pełna grawitacja).")]
        [Range(0f, 1f)] public float lateralSlopeInfluence = 0.3f;
        [Tooltip("Skuteczność skrętu w powietrzu (0..1).")]
        [Range(0f, 1f)] public float airControl = 0.5f;
        public float trackHalfWidth = 36f;

        public MotionSettings Clone() => (MotionSettings)MemberwiseClone();
    }
}
