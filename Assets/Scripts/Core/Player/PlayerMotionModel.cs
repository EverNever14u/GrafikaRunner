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

        readonly ITerrainField field;
        readonly MotionSettings settings;

        public PlayerMotionModel(ITerrainField field, MotionSettings settings)
        {
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Wygoda dla torów 1D (testy): profil h(z) owinięty w pole niezależne od x.</summary>
        public PlayerMotionModel(IHeightProfile profile, MotionSettings settings)
            : this(profile == null ? null : new ProfileField(profile, settings?.trackHalfWidth ?? 0f), settings)
        {
        }

        public PlayerState CreateStartState(float z)
        {
            var ground = field.Sample(0f, z);
            Direction(ground.DhDz, out float cos, out float sin);
            float speed = settings.startSpeed;
            return new PlayerState(0f, ground.Height, z, speed * cos, speed * sin, false);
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
            float slope0 = field.Sample(s.X, s.Z).DhDz;
            Direction(slope0, out float cos0, out float sin0);

            float speed = s.Speed;
            speed += (-g * sin0 - settings.linearDrag * speed) * dt;
            speed = ClampSpeed(speed, cos0);

            float vz = speed * cos0;
            float z1 = s.Z + vz * dt;
            float x1 = Lateral(s.X, input, dt);

            var ground1 = field.Sample(x1, z1);
            float slope1 = ground1.DhDz;
            Direction(slope1, out float cos1, out float sin1);
            float vyFollowing = speed * sin1;

            float required = LaunchRule.RequiredVerticalAcceleration(s.VY, vyFollowing, dt);
            if (LaunchRule.ShouldLaunch(required, g))
            {
                // ziemia ucieka spod gracza — kontynuujemy lot z dotychczasową prędkością pionową
                var flying = new PlayerState(s.X, s.Y, s.Z, vz, s.VY, true);
                return AirStep(flying, input, dt);
            }

            return new PlayerState(x1, ground1.Height, z1, speed * cos1, vyFollowing, false);
        }

        PlayerState AirStep(PlayerState s, PlayerInput input, float dt)
        {
            float g = Gravity(input);
            float vy = s.VY - g * dt;
            float vz = Math.Min(Math.Max(s.VZ, settings.minForwardSpeed), settings.maxSpeed);
            float z = s.Z + vz * dt;
            float y = s.Y + vy * dt;
            float x = Lateral(s.X, input, dt);

            var ground = field.Sample(x, z);
            if (y > ground.Height) return new PlayerState(x, y, z, vz, vy, true);

            // lądowanie: zachowujemy tylko składową prędkości styczną do zbocza
            Direction(ground.DhDz, out float cos, out float sin);
            float speed = ClampSpeed(vz * cos + vy * sin, cos);
            return new PlayerState(x, ground.Height, z, speed * cos, speed * sin, false);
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
