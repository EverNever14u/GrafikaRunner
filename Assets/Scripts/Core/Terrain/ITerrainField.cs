namespace ToTheStars.Core.Terrain
{
    /// <summary>Wysokość terenu i jej gradient w punkcie (x, z).</summary>
    public readonly struct TerrainSample
    {
        public readonly float Height;
        /// <summary>∂h/∂x — nachylenie w bok.</summary>
        public readonly float DhDx;
        /// <summary>∂h/∂z — nachylenie wzdłuż trasy.</summary>
        public readonly float DhDz;

        public TerrainSample(float height, float dhDx, float dhDz)
        {
            Height = height;
            DhDx = dhDx;
            DhDz = dhDz;
        }

        public static TerrainSample operator +(TerrainSample a, TerrainSample b) =>
            new TerrainSample(a.Height + b.Height, a.DhDx + b.DhDx, a.DhDz + b.DhDz);
    }

    /// <summary>Teren 2D h(x, z) — źródło prawdy dla rozgrywki (fizyka) i dla siatki.</summary>
    public interface ITerrainField
    {
        /// <summary>Połowa szerokości pasa jazdy (gracz porusza się w |x| ≤ TrackHalfWidth).</summary>
        float TrackHalfWidth { get; }

        float Height(float x, float z);

        TerrainSample Sample(float x, float z);
    }
}
