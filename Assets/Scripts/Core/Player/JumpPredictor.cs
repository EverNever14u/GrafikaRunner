using System;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Core.Player
{
    /// <summary>Przewidziany skok: miejsce oderwania, parabola lotu i miejsce lądowania (stała prędkość postępowa).</summary>
    public readonly struct PredictedJump
    {
        public readonly float LaunchZ, LaunchY, LaunchVY, LandZ, Speed, Gravity;

        public PredictedJump(float launchZ, float launchY, float launchVY, float landZ, float speed, float gravity)
        {
            LaunchZ = launchZ; LaunchY = launchY; LaunchVY = launchVY; LandZ = landZ; Speed = speed; Gravity = gravity;
        }

        /// <summary>Wysokość statku w locie: y = y₀ + vy·t − ½·g·t², t = (z − z₀) / v.</summary>
        public float HeightAt(float z)
        {
            float t = (z - LaunchZ) / Speed;
            return LaunchY + LaunchVY * t - 0.5f * Gravity * t * t;
        }

        /// <summary>Najwyższy punkt lotu (vy = 0), ograniczony do odcinka lotu.</summary>
        public float ApexZ => Math.Min(Math.Max(LaunchZ + Math.Max(0f, LaunchVY) / Gravity * Speed, LaunchZ), LandZ);
    }

    /// <summary>
    /// Przewiduje skok statku jadącego prosto wzdłuż trasy (stałe x, stała prędkość): na ziemi prędkość pionowa wynika
    /// z nachylenia (vy = v·∂h/∂z), a oderwanie następuje według tej samej reguły co w grze (<see cref="LaunchRule"/>:
    /// potrzebne przyspieszenie w dół większe niż grawitacja); dalej rzut ukośny do lądowania. Używane przez generator
    /// przeszkód, żeby stawiać drony na torze lotu za grzbietami.
    /// </summary>
    public static class JumpPredictor
    {
        /// <summary>Krok przewidywania [m] — do planowania przeszkód wystarcza (krzywizna grzbietu zmienia się na metrach).</summary>
        const float Step = 0.5f;

        public static bool TryFind(ITerrainField field, float x, float zFrom, float zTo, float speed, float gravity,
            out PredictedJump jump, float launchNotBefore = float.MinValue, float minFlight = 0f)
        {
            jump = default;
            if (field == null || speed <= 0f || gravity <= 0f || zTo <= zFrom) return false;

            float dt = Step / speed;
            float vy = speed * field.Sample(x, zFrom).DhDz;
            for (float z = zFrom; z + Step <= zTo; z += Step)
            {
                float vyNext = speed * field.Sample(x, z + Step).DhDz;
                if (LaunchRule.ShouldLaunch(LaunchRule.RequiredVerticalAcceleration(vy, vyNext, dt), gravity))
                {
                    float launchY = field.Height(x, z);
                    float landZ = Land(field, x, z, launchY, vy, speed, gravity, zTo);
                    if (z >= launchNotBefore && landZ - z >= minFlight)
                    {
                        jump = new PredictedJump(z, launchY, vy, landZ, speed, gravity);
                        return true;
                    }
                    // wcześniejszy albo krótki podskok (np. na drobnej nierówności podjazdu) — szukamy dalej od miejsca lądowania
                    z = landZ - Step;
                    vyNext = speed * field.Sample(x, landZ).DhDz;
                }
                vy = vyNext;
            }
            return false;
        }

        static float Land(ITerrainField field, float x, float launchZ, float y0, float vy0, float speed, float gravity, float zTo)
        {
            for (float z = launchZ + Step; z <= zTo; z += Step)
            {
                float t = (z - launchZ) / speed;
                if (y0 + vy0 * t - 0.5f * gravity * t * t <= field.Height(x, z)) return z;
            }
            return zTo;
        }
    }
}
