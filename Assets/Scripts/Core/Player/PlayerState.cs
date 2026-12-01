using System;

namespace ToTheStars.Core.Player
{
    /// <summary>Niemutowalny stan gracza. Z — wzdłuż trasy, X — w bok, Y — wysokość.</summary>
    public readonly struct PlayerState
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        /// <summary>Prędkość postępowa (wzdłuż osi Z).</summary>
        public readonly float VZ;

        /// <summary>Prędkość pionowa.</summary>
        public readonly float VY;

        public readonly bool Airborne;

        public PlayerState(float x, float y, float z, float vz, float vy, bool airborne)
        {
            X = x; Y = y; Z = z; VZ = vz; VY = vy; Airborne = airborne;
        }

        public float ForwardSpeed => VZ;
        public float Speed => (float)Math.Sqrt(VZ * VZ + VY * VY);

        public override string ToString() =>
            $"(x={X:F2}, y={Y:F2}, z={Z:F2}, vz={VZ:F2}, vy={VY:F2}, air={Airborne})";
    }
}
