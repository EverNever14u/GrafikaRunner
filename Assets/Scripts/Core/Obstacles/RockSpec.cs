namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Skała (także fragment ściany skalnej): eliptyczna w poziomie — <see cref="Radius"/> w poprzek toru (x),
    /// <see cref="RadiusZ"/> wzdłuż toru (z). Szersze niż dłuższe skały wymuszają skręt / dash.
    /// </summary>
    public readonly struct RockSpec : IObstacle
    {
        public readonly float X;
        public readonly float Z;
        /// <summary>Wysokość terenu pod skałą.</summary>
        public readonly float BaseY;
        /// <summary>Półszerokość w x (zderzenie i skala modelu).</summary>
        public readonly float Radius;
        /// <summary>Półdługość w z (zderzenie i skala modelu).</summary>
        public readonly float RadiusZ;
        /// <summary>Wysokość nad podstawą (zderzenie i skala modelu).</summary>
        public readonly float Height;
        public readonly int Variant;
        /// <summary>Obrót modelu wokół osi y [°] — 0 lub 180, żeby elipsa zderzenia zgadzała się z modelem.</summary>
        public readonly float Yaw;
        /// <summary>
        /// Dodatkowe poszerzenie modelu w x (tylko wygląd). Fragmenty ścian mają &gt; 1, żeby wizualnie na siebie nachodziły —
        /// model nigdy nie może być mniejszy niż strefa zderzenia („niewidzialna ściana”).
        /// </summary>
        public readonly float VisualScaleX;

        public float TopY => BaseY + Height;
        public float MinZ => Z - RadiusZ;
        public float MaxZ => Z + RadiusZ;

        public RockSpec(float x, float z, float baseY, float radius, float height, int variant, float yaw,
            float radiusZ = -1f, float visualScaleX = 1f)
        {
            X = x; Z = z; BaseY = baseY; Radius = radius; Height = height; Variant = variant; Yaw = yaw;
            RadiusZ = radiusZ > 0f ? radiusZ : radius;
            VisualScaleX = visualScaleX > 0f ? visualScaleX : 1f;
        }

        public bool IsHit(in ShipSweep s) =>
            ObstacleHitRule.IsHitEllipse(s.X0, s.Z0, s.X1, s.Z1, s.BottomY, s.Radius, X, Z, Radius, RadiusZ, TopY);
    }
}
