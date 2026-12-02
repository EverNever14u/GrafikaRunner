using System;

namespace ToTheStars.Core.Player
{
    /// <summary>Niemutowalny stan gracza. Z — wzdłuż trasy, X — w bok, Y — wysokość.</summary>
    public readonly struct PlayerState
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        /// <summary>Prędkość boczna.</summary>
        public readonly float VX;

        /// <summary>Prędkość pionowa.</summary>
        public readonly float VY;

        /// <summary>Prędkość postępowa (wzdłuż osi Z).</summary>
        public readonly float VZ;

        public readonly bool Airborne;

        /// <summary>Nurkowanie włączone kliknięciem w powietrzu — trwa do lądowania.</summary>
        public readonly bool Diving;

        /// <summary>Pozostały czas do możliwości kolejnego dasha [s].</summary>
        public readonly float DashCooldownLeft;

        public PlayerState(float x, float y, float z, float vz, float vy, bool airborne, float vx = 0f,
            bool diving = false, float dashCooldownLeft = 0f)
        {
            X = x; Y = y; Z = z; VX = vx; VY = vy; VZ = vz; Airborne = airborne;
            Diving = diving;
            DashCooldownLeft = dashCooldownLeft;
        }

        public float ForwardSpeed => VZ;

        /// <summary>Prędkość w płaszczyźnie jazdy (z, y) — bez ruchu bocznego.</summary>
        public float Speed => (float)Math.Sqrt(VZ * VZ + VY * VY);

        /// <summary>Kopia z nowym ruchem; zachowuje nurkowanie i stan dasha.</summary>
        public PlayerState WithMotion(float x, float y, float z, float vz, float vy, bool airborne, float vx) =>
            new PlayerState(x, y, z, vz, vy, airborne, vx, Diving, DashCooldownLeft);

        public PlayerState WithDiving(bool diving) =>
            new PlayerState(X, Y, Z, VZ, VY, Airborne, VX, diving, DashCooldownLeft);

        public PlayerState WithDashCooldown(float cooldownLeft) =>
            new PlayerState(X, Y, Z, VZ, VY, Airborne, VX, Diving, cooldownLeft);

        public override string ToString() =>
            $"(x={X:F2}, y={Y:F2}, z={Z:F2}, vx={VX:F2}, vy={VY:F2}, vz={VZ:F2}, air={Airborne}, dive={Diving}, dashCooldown={DashCooldownLeft:F2})";
    }
}
