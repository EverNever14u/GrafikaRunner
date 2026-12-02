using System;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Start w gwiazdy jako funkcja czasu: statek leci <b>po prostej</b> w kierunku, w jakim wybił się z rampy (kąt bez zmian,
    /// w granicach min–max), coraz szybciej — ruch jednostajnie przyspieszony od prędkości zjazdu z rampy. Niebo ciemnieje
    /// do kosmosu, pojawiają się gwiazdy.
    /// </summary>
    public readonly struct LaunchSequence
    {
        readonly Vector3 start;
        readonly Vector3 direction;
        readonly float startSpeed;
        readonly float pitch;
        readonly FinaleSettings s;

        public LaunchSequence(Vector3 startPosition, Vector3 startVelocity, FinaleSettings settings)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            start = startPosition;

            // kąt wybicia z rampy (bez dryfu w bok), w granicach
            float vy = startVelocity.y, vz = Math.Max(0f, startVelocity.z);
            float angle = vy <= 0f && vz <= 0f ? s.minLaunchPitch : (float)(Math.Atan2(vy, vz) * 180.0 / Math.PI);
            pitch = Math.Min(Math.Max(angle, s.minLaunchPitch), Math.Max(s.minLaunchPitch, s.maxPitch));

            float rad = pitch * Mathf.Deg2Rad;
            direction = new Vector3(0f, (float)Math.Sin(rad), (float)Math.Cos(rad));
            startSpeed = Math.Max(0f, Vector3.Dot(new Vector3(0f, vy, vz), direction));
        }

        float Distance(float t) => startSpeed * t + 0.5f * Math.Max(0f, s.launchAcceleration) * t * t;

        public Vector3 PositionAt(float t) => start + direction * Distance(Math.Max(0f, t));

        public Vector3 VelocityAt(float t) => direction * (startSpeed + Math.Max(0f, s.launchAcceleration) * Math.Max(0f, t));

        /// <summary>Kąt lotu [°] — stały: statek leci prosto, tak jak wystrzelił.</summary>
        public float PitchAt(float t) => pitch;

        /// <summary>0 = zwykłe niebo, 1 = kosmos.</summary>
        public float SkyBlend(float t)
        {
            if (s.skyDuration <= 0f) return t >= s.skyDelay ? 1f : 0f;
            return (float)Smooth.Step((t - s.skyDelay) / s.skyDuration);
        }

        /// <summary>Jasność gwiazd: pojawiają się, gdy niebo jest już wystarczająco ciemne.</summary>
        public float StarsAlpha(float t) => (float)Smooth.Step((SkyBlend(t) - 0.3) / 0.7);
    }
}
