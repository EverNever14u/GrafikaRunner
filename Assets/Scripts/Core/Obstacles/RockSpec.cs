namespace ToTheStars.Core.Obstacles
{
    /// <summary>Jedna skała: położenie, wysokość podstawy, rozmiar zderzenia i wariant wyglądu.</summary>
    public readonly struct RockSpec
    {
        public readonly float X;
        public readonly float Z;
        /// <summary>Wysokość terenu pod skałą.</summary>
        public readonly float BaseY;
        /// <summary>Promień w poziomie (zderzenie i skala modelu).</summary>
        public readonly float Radius;
        /// <summary>Wysokość nad podstawą (zderzenie i skala modelu).</summary>
        public readonly float Height;
        public readonly int Variant;
        /// <summary>Obrót modelu wokół osi y [°] (tylko wygląd).</summary>
        public readonly float Yaw;

        public float TopY => BaseY + Height;

        public RockSpec(float x, float z, float baseY, float radius, float height, int variant, float yaw)
        {
            X = x; Z = z; BaseY = baseY; Radius = radius; Height = height; Variant = variant; Yaw = yaw;
        }
    }
}
