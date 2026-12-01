using System;

namespace ToTheStars.Core.Terrain
{
    public enum DuneKind
    {
        /// <summary>Pojedyncza wydma w pasie jazdy — można ją ominąć albo z niej wyskoczyć.</summary>
        Single,
        /// <summary>Grzbiet przecinający cały tor — nie da się go ominąć.</summary>
        Ridge
    }

    /// <summary>
    /// Jedna wydma o zwartym nośniku (poza prostokątem footprintu wysokość = 0):
    /// <code>
    ///   h(x, z) = H · Px(x) · Pz(z − crest(x))
    ///   Pz: łagodny podjazd (windward) do grzbietu, stromy zjazd (slip) za nim — asymetria jak u prawdziwych wydm
    ///   Px: Single — kopuła S(1 − |u|); Ridge — pełna wysokość z wygaszeniem na końcach
    ///   crest(x) = crestZ + A·sin(k·(x − cx) + φ) + horn·u²   (wygięty grzbiet / półksiężyc)
    /// </code>
    /// Wszystkie przejścia to smootherstep (C2), więc gradient jest ciągły i liczony analitycznie.
    /// </summary>
    public sealed class DuneFeature
    {
        /// <summary>max S'(t) = 30/16 — przekrój grzbietu (Ridge).</summary>
        const double RidgeSlopeCoefficient = 1.875;

        /// <summary>
        /// max |d/dv S(1 − v²)| = max 60·v⁵·(1 − v²)², osiągane dla v² = 5/9 → ≈ 2.7257 (zaokrąglone w górę) — Single.
        /// </summary>
        const double SingleSlopeCoefficient = 2.726;

        /// <summary>Maks. nachylenie podjazdu = współczynnik · wysokość / długość podjazdu.</summary>
        public static double SlopeCoefficient(DuneKind kind) =>
            kind == DuneKind.Ridge ? RidgeSlopeCoefficient : SingleSlopeCoefficient;

        readonly double cx, crestZ, halfWidth, edgeFade, height, windward, slip;
        readonly double curveAmplitude, curveK, curvePhase, hornAmplitude;

        public DuneKind Kind { get; }
        public float Height => (float)height;
        public float CrestZ => (float)crestZ;
        public float CenterX => (float)cx;

        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }

        /// <summary>Zakres x, w którym wydma ma pełną wysokość (dla Single — tylko środek).</summary>
        public float FullHeightMinX => Kind == DuneKind.Ridge ? (float)(cx - (halfWidth - edgeFade)) : (float)cx;
        public float FullHeightMaxX => Kind == DuneKind.Ridge ? (float)(cx + (halfWidth - edgeFade)) : (float)cx;

        /// <summary>Górne ograniczenie nachylenia podjazdu ∂h/∂z.</summary>
        public float MaxWindwardSlope => (float)(height * SlopeCoefficient(Kind) / windward);

        DuneFeature(DuneKind kind, double cx, double crestZ, double halfWidth, double edgeFade, double height,
            double windward, double slip, double curveAmplitude, double curveWavelength, double curvePhase,
            double hornAmplitude)
        {
            if (halfWidth <= 0) throw new ArgumentException("halfWidth must be > 0");
            if (height <= 0) throw new ArgumentException("height must be > 0");
            if (windward <= 0 || slip <= 0) throw new ArgumentException("windward and slip must be > 0");
            if (kind == DuneKind.Ridge && (edgeFade <= 0 || edgeFade > halfWidth))
                throw new ArgumentException("edgeFade must be in (0, halfWidth]");
            if (curveAmplitude != 0 && curveWavelength <= 0)
                throw new ArgumentException("curveWavelength must be > 0 when the crest is curved");

            Kind = kind;
            this.cx = cx;
            this.crestZ = crestZ;
            this.halfWidth = halfWidth;
            this.edgeFade = edgeFade;
            this.height = height;
            this.windward = windward;
            this.slip = slip;
            this.curveAmplitude = curveAmplitude;
            curveK = curveWavelength > 0 ? 2 * Math.PI / curveWavelength : 0;
            this.curvePhase = curvePhase;
            this.hornAmplitude = hornAmplitude;

            double maxOffset = Math.Abs(curveAmplitude) + Math.Abs(hornAmplitude);
            MinX = (float)(cx - halfWidth);
            MaxX = (float)(cx + halfWidth);
            MinZ = (float)(crestZ - windward - maxOffset);
            MaxZ = (float)(crestZ + slip + maxOffset);
        }

        public static DuneFeature Single(float centerX, float crestZ, float halfWidth, float height,
            float windward, float slip, float hornAmplitude) =>
            new DuneFeature(DuneKind.Single, centerX, crestZ, halfWidth, 0, height, windward, slip, 0, 0, 0, hornAmplitude);

        public static DuneFeature Ridge(float crestZ, float halfWidth, float edgeFade, float height,
            float windward, float slip, float curveAmplitude, float curveWavelength, float curvePhase) =>
            new DuneFeature(DuneKind.Ridge, 0, crestZ, halfWidth, edgeFade, height, windward, slip,
                curveAmplitude, curveWavelength, curvePhase, 0);

        public bool Contains(float x, float z) => x > MinX && x < MaxX && z > MinZ && z < MaxZ;

        public TerrainSample Sample(float x, float z)
        {
            if (!Contains(x, z)) return default;

            double dx = x - cx;
            double ax = Math.Abs(dx);
            if (ax >= halfWidth) return default;

            if (Kind == DuneKind.Single) return SampleSingle(dx, z);

            // --- przekrój w poprzek (x) ---
            double px, dpx;
            double sign = dx >= 0 ? 1 : -1;
            if (Kind == DuneKind.Single)
            {
                double t = 1 - ax / halfWidth;
                px = Smooth.Step(t);
                dpx = -Smooth.StepD1(t) / halfWidth * sign;
            }
            else
            {
                double t = (halfWidth - ax) / edgeFade;
                px = Smooth.Step(t);
                dpx = -Smooth.StepD1(t) / edgeFade * sign;
            }

            // --- położenie grzbietu ---
            double u = dx / halfWidth;
            double arg = curveK * dx + curvePhase;
            double offset = curveAmplitude * Math.Sin(arg) + hornAmplitude * u * u;
            double dOffset = curveAmplitude * curveK * Math.Cos(arg) + 2 * hornAmplitude * u / halfWidth;

            // --- przekrój wzdłuż (z) ---
            double d = z - (crestZ + offset);
            double pz, dpz;
            if (d <= -windward || d >= slip) return default;
            if (d <= 0)
            {
                double t = 1 + d / windward;
                pz = Smooth.Step(t);
                dpz = Smooth.StepD1(t) / windward;
            }
            else
            {
                double t = 1 - d / slip;
                pz = Smooth.Step(t);
                dpz = -Smooth.StepD1(t) / slip;
            }

            double h = height * px * pz;
            double dhdz = height * px * dpz;
            double dhdx = height * (dpx * pz - px * dpz * dOffset);
            return new TerrainSample((float)h, (float)dhdx, (float)dhdz);
        }

        /// <summary>
        /// Wydma pojedyncza — zaokrąglony pagórek z szeroką podstawą (nie „skrzynka” ani „namiot”):
        /// q = u² + v², u = dx/halfWidth, v = d/windward (przed grzbietem) lub d/slip (za grzbietem),
        /// h = H·S(1 − q). Funkcja q jest gładka także w środku, asymetria podjazd/zjazd i rogi półksiężyca zostają.
        /// </summary>
        TerrainSample SampleSingle(double dx, double z)
        {
            double u = dx / halfWidth;
            double offset = hornAmplitude * u * u;
            double dOffset = 2 * hornAmplitude * u / halfWidth;

            double d = z - (crestZ + offset);
            double length = d <= 0 ? windward : slip;
            double v = d / length;

            double q = u * u + v * v;
            if (q >= 1) return default;

            double t = 1 - q;
            double h = height * Smooth.Step(t);

            // ∂h/∂q = −H·S'(1 − q);  ∂q/∂u = 2u;  ∂q/∂v = 2v
            double dhdq = -height * Smooth.StepD1(t);
            double dvdz = 1 / length;
            double dvdx = -dOffset / length;
            double dudx = 1 / halfWidth;

            double dhdx = dhdq * (2 * u * dudx + 2 * v * dvdx);
            double dhdz = dhdq * 2 * v * dvdz;
            return new TerrainSample((float)h, (float)dhdx, (float)dhdz);
        }
    }
}
