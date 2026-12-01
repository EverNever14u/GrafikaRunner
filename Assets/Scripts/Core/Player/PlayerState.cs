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

        /// <summary>Pozostały czas trwania dasha [s].</summary>
        public readonly float DashTimeLeft;

        /// <summary>Pozostały czas do możliwości kolejnego dasha [s].</summary>
        public readonly float DashCooldownLeft;

        /// <summary>Kierunek trwającego dasha: -1 / +1 (0 = brak).</summary>
        public readonly int DashDirection;

        public PlayerState(float x, float y, float z, float vz, float vy, bool airborne, float vx = 0f,
            bool diving = false, float dashTimeLeft = 0f, float dashCooldownLeft = 0f, int dashDirection = 0)
        {
            X = x; Y = y; Z = z; VX = vx; VY = vy; VZ = vz; Airborne = airborne;
            Diving = diving;
            DashTimeLeft = dashTimeLeft;
            DashCooldownLeft = dashCooldownLeft;
            DashDirection = dashDirection;
        }

        public float ForwardSpeed => VZ;

        /// <summary>Prędkość w płaszczyźnie jazdy (z, y) — bez ruchu bocznego.</summary>
        public float Speed => (float)Math.Sqrt(VZ * VZ + VY * VY);

        public bool IsDashing => DashTimeLeft > 0f;

        /// <summary>Kopia z nowym ruchem; zachowuje nurkowanie i stan dasha.</summary>
        public PlayerState WithMotion(float x, float y, float z, float vz, float vy, bool airborne, float vx) =>
            new PlayerState(x, y, z, vz, vy, airborne, vx, Diving, DashTimeLeft, DashCooldownLeft, DashDirection);

        public PlayerState WithDiving(bool diving) =>
            new PlayerState(X, Y, Z, VZ, VY, Airborne, VX, diving, DashTimeLeft, DashCooldownLeft, DashDirection);

        public PlayerState WithDash(float timeLeft, float cooldownLeft, int direction) =>
            new PlayerState(X, Y, Z, VZ, VY, Airborne, VX, Diving, timeLeft, cooldownLeft, direction);

        public override string ToString() =>
            $"(x={X:F2}, y={Y:F2}, z={Z:F2}, vx={VX:F2}, vy={VY:F2}, vz={VZ:F2}, air={Airborne}, dive={Diving}, dash={DashTimeLeft:F2}/{DashCooldownLeft:F2})";
    }
}
