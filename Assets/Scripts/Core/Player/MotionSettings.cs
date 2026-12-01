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

        [Header("Dash w bok")]
        [Tooltip("Prędkość boczna w trakcie dasha [m/s]. Dystans ≈ dashSpeed × dashDuration.")]
        public float dashSpeed = 32f;
        public float dashDuration = 0.2f;
        [Tooltip("Czas od rozpoczęcia dasha do możliwości kolejnego [s].")]
        public float dashCooldown = 1.5f;

        [Header("Prędkość")]
        public float linearDrag = 0.02f;
        [Tooltip("Opór kwadratowy — wyznacza prędkość graniczną przy boostach.")]
        public float quadraticDrag = 0.0015f;
        public float startSpeed = 12f;
        public float minForwardSpeed = 6f;
        public float maxSpeed = 120f;

        [Header("Ruch boczny (bezwładność)")]
        public float lateralAcceleration = 60f;
        [Tooltip("Wygaszanie prędkości bocznej [1/s]. Maks. prędkość boczna ≈ lateralAcceleration / lateralDamping.")]
        public float lateralDamping = 4f;
        public float maxLateralSpeed = 16f;
        [Tooltip("Jak mocno boczne nachylenie spycha statek (0 = wcale, 1 = pełna grawitacja).")]
        [Range(0f, 1f)] public float lateralSlopeInfluence = 0.3f;
        [Tooltip("Skuteczność skrętu w powietrzu (0..1).")]
        [Range(0f, 1f)] public float airControl = 0.5f;
        public float trackHalfWidth = 36f;

        public MotionSettings Clone() => (MotionSettings)MemberwiseClone();
    }
}
