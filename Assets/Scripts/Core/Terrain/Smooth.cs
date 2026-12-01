namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Smootherstep S(t) = 6t⁵ − 15t⁴ + 10t³ i jego pochodne.
    /// Klasa C2 — pierwsza i druga pochodna zerują się na krańcach, więc łączenia stref są gładkie.
    /// </summary>
    internal static class Smooth
    {
        public static double Step(double t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            return t * t * t * (t * (6 * t - 15) + 10);
        }

        public static double StepD1(double t)
        {
            if (t <= 0 || t >= 1) return 0;
            double u = t * (t - 1);
            return 30 * u * u;
        }

        public static double StepD2(double t)
        {
            if (t <= 0 || t >= 1) return 0;
            return 60 * t * (2 * t - 1) * (t - 1);
        }
    }
}
