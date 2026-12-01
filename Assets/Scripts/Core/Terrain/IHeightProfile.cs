namespace ToTheStars.Core.Terrain
{
    /// <summary>Wysokość trasy w funkcji odległości z oraz jej pochodne.</summary>
    public interface IHeightProfile
    {
        float Height(float z);

        /// <summary>Pierwsza pochodna dh/dz (nachylenie).</summary>
        float Slope(float z);

        /// <summary>Druga pochodna d²h/dz² (krzywizna) — potrzebna do warunku oderwania od grzbietu.</summary>
        float SecondDerivative(float z);
    }
}
