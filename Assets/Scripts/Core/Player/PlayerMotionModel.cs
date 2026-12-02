using System;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Core.Player
{
    /// <summary>
    /// Deterministyczny model ruchu statku po terenie 2D (bez fizyki Unity).
    /// <list type="bullet">
    /// <item>Wzdłuż trasy: przyspieszenie z wymiennej strategii <see cref="IBoostModel"/> − opór liniowy i kwadratowy.</item>
    /// <item>W bok: bezwładność (przyspieszenie od skrętu, wygaszanie), słabe spychanie przez boczne nachylenie.</item>
    /// <item>Oderwanie: <see cref="LaunchRule"/> na prędkości pionowej wynikającej z gradientu (∂h/∂z·vz + ∂h/∂x·vx).</item>
    /// <item>W powietrzu: rzut ukośny, słabszy skręt; lądowanie = rzut prędkości na płaszczyznę styczną.</item>
    /// <item>Zawsze do przodu: prędkość postępowa ≥ minForwardSpeed; |x| ≤ trackHalfWidth.</item>
    /// </list>
    /// Duże kroki są dzielone na stałe podkroki, więc wynik nie zależy od FPS.
    /// </summary>
    public class PlayerMotionModel
    {
        public const float Substep = 0.005f;

        readonly ITerrainField field;
        readonly MotionSettings settings;
        readonly IBoostModel boost;

        public PlayerMotionModel(ITerrainField field, MotionSettings settings, IBoostModel boost)
        {
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.boost = boost ?? throw new ArgumentNullException(nameof(boost));
        }

        public MotionSettings Settings => settings;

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

            // zdarzenia jednorazowe (kliknięcia) — raz na wywołanie, niezależnie od liczby podkroków
            state = ApplyEvents(state, input);
            input = input.WithoutEvents();

            int steps = Math.Max(1, (int)Math.Ceiling(dt / Substep - 1e-4f));
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                state = state.Airborne ? AirStep(state, input, h) : GroundStep(state, input, h);
                state = TickTimers(state, h);
            }
            return state;
        }

        /// <summary>
        /// Zdarzenia jednorazowe: dash (natychmiastowy teleport w bok) i nurkowanie. Wywoływane przez <see cref="Step"/>;
        /// publiczne, żeby kontroler mógł sprawdzić zderzenie od miejsca docelowego teleportu (a nie po drodze).
        /// </summary>
        public PlayerState ApplyEvents(PlayerState s, PlayerInput input)
        {
            if (input.Dash != 0 && s.DashCooldownLeft <= 0f)
                s = Teleport(s, input.Dash).WithDashCooldown(settings.dashCooldown);

            // nurkowanie: tylko w powietrzu; kasuje ruch w górę i trwa do lądowania
            if (input.DivePressed && s.Airborne && !s.Diving)
                s = s.WithMotion(s.X, s.Y, s.Z, s.VZ, Math.Min(s.VY, 0f), true, s.VX).WithDiving(true);

            return s;
        }

        /// <summary>Teleport w bok o dashDistance (przycięty do toru). Prędkości bez zmian; na ziemi statek stoi na terenie w nowym miejscu.</summary>
        PlayerState Teleport(PlayerState s, int direction)
        {
            float vx = s.VX;
            float x = ClampToTrack(s.X + Math.Sign(direction) * settings.dashDistance, ref vx);
            var ground = field.Sample(x, s.Z);

            if (s.Airborne && s.Y > ground.Height)
                return s.WithMotion(x, s.Y, s.Z, s.VZ, s.VY, true, vx);

            // na ziemi (albo w powietrzu, ale cel jest pod terenem) — statek ląduje na powierzchni w nowym miejscu
            float vy = s.VZ * ground.DhDz + vx * ground.DhDx;
            return s.WithMotion(x, ground.Height, s.Z, s.VZ, vy, false, vx).WithDiving(false);
        }

        static PlayerState TickTimers(PlayerState s, float dt)
        {
            if (s.DashCooldownLeft <= 0f) return s;
            return s.WithDashCooldown(Math.Max(0f, s.DashCooldownLeft - dt));
        }

        PlayerState GroundStep(PlayerState s, PlayerInput input, float dt)
        {
            var ground0 = field.Sample(s.X, s.Z);
            Direction(ground0.DhDz, out float cos0, out float sin0);

            // prędkość wzdłuż zbocza (w kierunku jazdy)
            float speed = s.VZ / cos0;
            float drag = settings.linearDrag * speed + settings.quadraticDrag * speed * speed;
            var context = new BoostContext(sin0, speed, settings.gravity, input, airborne: false, s.Z, drag);
            float acceleration = boost.Acceleration(context, dt) - drag;
            speed = ClampSpeed(speed + acceleration * dt, cos0);

            float vz = speed * cos0;
            float vx = Lateral(s, input, ground0.DhDx, airborne: false, dt);
            float z1 = s.Z + vz * dt;
            float x1 = ClampToTrack(s.X + vx * dt, ref vx);

            var ground1 = field.Sample(x1, z1);
            Direction(ground1.DhDz, out float cos1, out _);
            float vz1 = speed * cos1;
            float vyFollowing = vz1 * ground1.DhDz + vx * ground1.DhDx;

            // na ziemi zawsze zwykła grawitacja — brak „docisku” przyklejającego statek do grzbietów
            float required = LaunchRule.RequiredVerticalAcceleration(s.VY, vyFollowing, dt);
            if (LaunchRule.ShouldLaunch(required, settings.gravity))
            {
                // ziemia ucieka spod statku — kontynuujemy lot z dotychczasową prędkością pionową
                var flying = s.WithMotion(s.X, s.Y, s.Z, vz, s.VY, true, vx);
                return AirStep(flying, input, dt);
            }

            return s.WithMotion(x1, ground1.Height, z1, vz1, vyFollowing, false, vx);
        }

        PlayerState AirStep(PlayerState s, PlayerInput input, float dt)
        {
            // dokładny rzut w obrębie podkroku (nie półjawny Euler, który „spada” 2× szybciej w pierwszym kroku
            // i kłóciłby się z regułą oderwania — statek lądowałby w tym samym podkroku, w którym się oderwał)
            float g = settings.gravity * (s.Diving ? settings.diveGravityMultiplier : 1f);
            float y = s.Y + s.VY * dt - 0.5f * g * dt * dt;
            float vy = s.VY - g * dt;
            float vz = Math.Min(Math.Max(s.VZ, settings.minForwardSpeed), settings.maxSpeed);
            float vx = Lateral(s, input, 0f, airborne: true, dt);
            float z = s.Z + vz * dt;
            float x = ClampToTrack(s.X + vx * dt, ref vx);

            var ground = field.Sample(x, z);
            if (y > ground.Height) return s.WithMotion(x, y, z, vz, vy, true, vx);

            // lądowanie: zostaje tylko składowa prędkości styczna do terenu
            float nx = -ground.DhDx, nz = -ground.DhDz;
            float inv = 1f / (float)Math.Sqrt(nx * nx + 1f + nz * nz);
            nx *= inv; float ny = inv; nz *= inv;
            float dot = vx * nx + vy * ny + vz * nz;
            float tx = vx - dot * nx;
            float tz = vz - dot * nz;

            Direction(ground.DhDz, out float cos, out _);
            float speed = ClampSpeed(tz / cos, cos);
            float landedVz = speed * cos;
            float maxLateral = settings.maxLateralSpeed * LateralSpeedFactor(landedVz);
            float landedVx = Math.Min(Math.Max(tx, -maxLateral), maxLateral);
            float landedVy = landedVz * ground.DhDz + landedVx * ground.DhDx;
            // lądowanie kończy nurkowanie
            return s.WithMotion(x, ground.Height, z, landedVz, landedVy, false, landedVx).WithDiving(false);
        }

        float Lateral(PlayerState s, PlayerInput input, float slopeX, bool airborne, float dt)
        {
            float vx = s.VX;
            float steer = Math.Min(Math.Max(input.Horizontal, -1f), 1f);
            float speedFactor = LateralSpeedFactor(s.VZ);
            float acceleration = steer * settings.lateralAcceleration * speedFactor * (airborne ? settings.airControl : 1f);
            if (!airborne)
            {
                float sinX = slopeX / (float)Math.Sqrt(1f + slopeX * slopeX);
                acceleration -= settings.lateralSlopeInfluence * settings.gravity * sinX;
            }

            vx += (acceleration - settings.lateralDamping * vx) * dt;
            float maxLateral = settings.maxLateralSpeed * speedFactor;
            return Math.Min(Math.Max(vx, -maxLateral), maxLateral);
        }

        /// <summary>Szybciej lecisz → szybciej skręcasz: mnożnik ≥ 1 powyżej prędkości odniesienia, z limitem.</summary>
        float LateralSpeedFactor(float forwardSpeed)
        {
            if (settings.lateralReferenceSpeed <= 0f) return 1f;
            float factor = forwardSpeed / settings.lateralReferenceSpeed;
            return Math.Min(Math.Max(factor, 1f), Math.Max(1f, settings.lateralMaxMultiplier));
        }

        float ClampToTrack(float x, ref float vx)
        {
            float hw = settings.trackHalfWidth;
            if (x > hw) { if (vx > 0f) vx = 0f; return hw; }
            if (x < -hw) { if (vx < 0f) vx = 0f; return -hw; }
            return x;
        }

        float ClampSpeed(float speed, float cos)
        {
            float minAlongSlope = settings.minForwardSpeed / cos;
            return Math.Min(Math.Max(speed, minAlongSlope), settings.maxSpeed);
        }

        static void Direction(float slope, out float cos, out float sin)
        {
            cos = 1f / (float)Math.Sqrt(1f + slope * slope);
            sin = slope * cos;
        }
    }
}
