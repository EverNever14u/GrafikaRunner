using System;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Core.Player
{
    /// <summary>
    /// Deterministyczny model ruchu gracza po profilu terenu (bez fizyki Unity).
    /// <list type="bullet">
    /// <item>Na ziemi: przyspieszenie wzdłuż zbocza a = −g·sinθ − drag·v (docisk zwiększa g).</item>
    /// <item>Oderwanie: <see cref="LaunchRule"/>.</item>
    /// <item>W powietrzu: rzut ukośny; przy lądowaniu prędkość rzutowana na zbocze.</item>
    /// <item>Zawsze do przodu: prędkość postępowa ≥ minForwardSpeed.</item>
    /// </list>
    /// Duże kroki są dzielone na stałe podkroki, więc wynik nie zależy od FPS.
    /// </summary>
    public class PlayerMotionModel
    {
        public const float Substep = 0.005f;

        readonly IHeightProfile profile;
        readonly MotionSettings settings;

        public PlayerMotionModel(IHeightProfile profile, MotionSettings settings)
        {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public PlayerState CreateStartState(float z)
        {
            float slope = profile.Slope(z);
            Direction(slope, out float cos, out float sin);
            float speed = settings.startSpeed;
            return new PlayerState(0f, profile.Height(z), z, speed * cos, speed * sin, false);
        }

        public PlayerState Step(PlayerState state, PlayerInput input, float dt)
        {
            if (dt <= 0f) return state;

            int steps = Math.Max(1, (int)Math.Ceiling(dt / Substep - 1e-4f));
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
                state = state.Airborne ? AirStep(state, input, h) : GroundStep(state, input, h);
            return state;
        }

        PlayerState GroundStep(PlayerState s, PlayerInput input, float dt)
        {
            float g = Gravity(input);
            float slope0 = profile.Slope(s.Z);
            Direction(slope0, out float cos0, out float sin0);

            float speed = s.Speed;
            speed += (-g * sin0 - settings.linearDrag * speed) * dt;
            speed = ClampSpeed(speed, cos0);

            float vz = speed * cos0;
            float z1 = s.Z + vz * dt;
            float x1 = Lateral(s.X, input, dt);

            float slope1 = profile.Slope(z1);
            Direction(slope1, out float cos1, out float sin1);
            float vyFollowing = speed * sin1;

            float required = LaunchRule.RequiredVerticalAcceleration(s.VY, vyFollowing, dt);
            if (LaunchRule.ShouldLaunch(required, g))
            {
                // ziemia ucieka spod gracza — kontynuujemy lot z dotychczasową prędkością pionową
                var flying = new PlayerState(s.X, s.Y, s.Z, vz, s.VY, true);
                return AirStep(flying, input, dt);
            }

            return new PlayerState(x1, profile.Height(z1), z1, speed * cos1, vyFollowing, false);
        }

        PlayerState AirStep(PlayerState s, PlayerInput input, float dt)
        {
            float g = Gravity(input);
            float vy = s.VY - g * dt;
            float vz = Math.Min(Math.Max(s.VZ, settings.minForwardSpeed), settings.maxSpeed);
            float z = s.Z + vz * dt;
            float y = s.Y + vy * dt;
            float x = Lateral(s.X, input, dt);

            float ground = profile.Height(z);
            if (y > ground) return new PlayerState(x, y, z, vz, vy, true);

            // lądowanie: zachowujemy tylko składową prędkości styczną do zbocza
            float slope = profile.Slope(z);
            Direction(slope, out float cos, out float sin);
            float speed = ClampSpeed(vz * cos + vy * sin, cos);
            return new PlayerState(x, ground, z, speed * cos, speed * sin, false);
        }

        float Gravity(PlayerInput input) =>
            settings.gravity * (input.Dive ? settings.diveGravityMultiplier : 1f);

        float ClampSpeed(float speed, float cos)
        {
            float minAlongSlope = settings.minForwardSpeed / cos;
            return Math.Min(Math.Max(speed, minAlongSlope), settings.maxSpeed);
        }

        float Lateral(float x, PlayerInput input, float dt)
        {
            float dir = Math.Min(Math.Max(input.Horizontal, -1f), 1f);
            float hw = settings.trackHalfWidth;
            return Math.Min(Math.Max(x + dir * settings.lateralSpeed * dt, -hw), hw);
        }

        static void Direction(float slope, out float cos, out float sin)
        {
            cos = 1f / (float)Math.Sqrt(1f + slope * slope);
            sin = slope * cos;
        }
    }
}
