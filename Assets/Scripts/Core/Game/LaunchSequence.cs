using System;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Start w gwiazdy jako funkcja czasu: statek odpala silniki i leci coraz szybciej w górę (ruch jednostajnie przyspieszony
    /// od prędkości, z jaką zjechał z rampy), dziób zadziera się w stronę lotu, niebo ciemnieje do kosmosu, pojawiają się gwiazdy.
    /// </summary>
    public readonly struct LaunchSequence
    {
        readonly Vector3 start;
        readonly Vector3 velocity;
        readonly Vector3 acceleration;
        readonly FinaleSettings s;

        public LaunchSequence(Vector3 startPosition, Vector3 startVelocity, FinaleSettings settings)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            start = startPosition;
            velocity = new Vector3(0f, Math.Max(0f, startVelocity.y), Math.Max(0f, startVelocity.z)); // bez dryfu w bok
            acceleration = new Vector3(0f, s.launchAccelerationUp, s.launchAccelerationForward);
        }

        public Vector3 PositionAt(float t)
        {
            t = Math.Max(0f, t);
            return start + velocity * t + 0.5f * t * t * acceleration;
        }

        public Vector3 VelocityAt(float t) => velocity + acceleration * Math.Max(0f, t);

        /// <summary>Zadarcie dziobu [°] w stronę lotu, z limitem.</summary>
        public float PitchAt(float t)
        {
            var v = VelocityAt(t);
            float pitch = (float)(Math.Atan2(v.y, Math.Max(1e-3f, v.z)) * 180.0 / Math.PI);
            return Math.Min(pitch, s.maxPitch);
        }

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
