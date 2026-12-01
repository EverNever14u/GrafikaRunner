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
    /// Jedna wydma o zwartym nośniku (poza prostokątem footprintu wysokość = 0).
    /// <code>
    ///   crest(x) = crestZ + A·C(x) + horn·u²          — nieregularny grzbiet (C = szum 1D) / rogi półksiężyca
    ///   H(x)     = H·(1 + var·V(x))                    — wysokość zmienna wzdłuż grzbietu (V = szum 1D)
    ///   Ridge:  h = H(x) · Px(x) · Pz(z − crest(x))    — łagodny podjazd, stromy zjazd, wygaszanie na końcach
    ///   Single: h = H · S(1 − (u² + v²))               — zaokrąglony pagórek z szeroką podstawą
    /// </code>
    /// Wszystkie przejścia to smootherstep (C2), gradient liczony analitycznie.
    /// </summary>
    public sealed class DuneFeature
    {
        /// <summary>max S'(t) = 30/16 — przekrój grzbietu (Ridge).</summary>
        const double RidgeSlopeCoefficient = 1.875;

        /// <summary>max |d/dv S(1 − v²)| = max 60·v⁵·(1 − v²)² dla v² = 5/9 → ≈ 2.7257 (zaokrąglone w górę) — Single.</summary>
        const double SingleSlopeCoefficient = 2.726;

        /// <summary>Wahania wysokości grzbietu mają skalę nieco krótszą niż wygięcie grzbietu.</summary>
        const double HeightNoiseScaleFactor = 1.4;

        readonly double cx, crestZ, halfWidth, edgeFade, height, windward, slip;
        readonly double curveAmplitude, curveScale, hornAmplitude, heightVariation;
        readonly int curveSeed, heightSeed;

        public DuneKind Kind { get; }
        public float Height => (float)height;
        public float CrestZ => (float)crestZ;
        public float CenterX => (float)cx;
        public float CurveAmplitude => (float)curveAmplitude;
        public float HeightVariation => (float)heightVariation;

        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }

        /// <summary>Zakres x, w którym przekrój poprzeczny grzbietu jest pełny (dla Single — tylko środek).</summary>
        public float FullHeightMinX => Kind == DuneKind.Ridge ? (float)(cx - (halfWidth - edgeFade)) : (float)cx;
        public float FullHeightMaxX => Kind == DuneKind.Ridge ? (float)(cx + (halfWidth - edgeFade)) : (float)cx;

        /// <summary>Maks. nachylenie podjazdu = współczynnik · wysokość / długość podjazdu.</summary>
        public static double SlopeCoefficient(DuneKind kind) =>
            kind == DuneKind.Ridge ? RidgeSlopeCoefficient : SingleSlopeCoefficient;

        /// <summary>Górne ograniczenie nachylenia podjazdu ∂h/∂z (uwzględnia wahania wysokości).</summary>
        public float MaxWindwardSlope =>
            (float)(height * (1 + heightVariation) * SlopeCoefficient(Kind) / windward);

        DuneFeature(DuneKind kind, double cx, double crestZ, double halfWidth, double edgeFade, double height,
            double windward, double slip, double curveAmplitude, double curveWavelength, double hornAmplitude,
            double heightVariation, int noiseSeed)
        {
            if (halfWidth <= 0) throw new ArgumentException("halfWidth must be > 0");
            if (height <= 0) throw new ArgumentException("height must be > 0");
            if (windward <= 0 || slip <= 0) throw new ArgumentException("windward and slip must be > 0");
            if (kind == DuneKind.Ridge && (edgeFade <= 0 || edgeFade > halfWidth))
                throw new ArgumentException("edgeFade must be in (0, halfWidth]");
            if (curveAmplitude != 0 && curveWavelength <= 0)
                throw new ArgumentException("curveWavelength must be > 0 when the crest is curved");
            if (heightVariation < 0 || heightVariation >= 1)
                throw new ArgumentException("heightVariation must be in [0, 1)");
            if (heightVariation > 0 && curveWavelength <= 0)
                throw new ArgumentException("curveWavelength must be > 0 when height varies");

            Kind = kind;
            this.cx = cx;
            this.crestZ = crestZ;
            this.halfWidth = halfWidth;
            this.edgeFade = edgeFade;
            this.height = height;
            this.windward = windward;
            this.slip = slip;
            this.curveAmplitude = curveAmplitude;
            curveScale = curveWavelength > 0 ? 1 / curveWavelength : 0;
            this.hornAmplitude = hornAmplitude;
            this.heightVariation = heightVariation;
            curveSeed = noiseSeed;
            heightSeed = noiseSeed ^ 0x3c6ef372;

            double maxOffset = Math.Abs(curveAmplitude) + Math.Abs(hornAmplitude);
            MinX = (float)(cx - halfWidth);
            MaxX = (float)(cx + halfWidth);
            MinZ = (float)(crestZ - windward - maxOffset);
            MaxZ = (float)(crestZ + slip + maxOffset);
        }

        public static DuneFeature Single(float centerX, float crestZ, float halfWidth, float height,
            float windward, float slip, float hornAmplitude,
            float curveAmplitude, float curveWavelength, int noiseSeed) =>
            new DuneFeature(DuneKind.Single, centerX, crestZ, halfWidth, 0, height, windward, slip,
                curveAmplitude, curveWavelength, hornAmplitude, 0, noiseSeed);

        public static DuneFeature Ridge(float crestZ, float halfWidth, float edgeFade, float height,
            float windward, float slip, float curveAmplitude, float curveWavelength,
            float heightVariation, int noiseSeed) =>
            new DuneFeature(DuneKind.Ridge, 0, crestZ, halfWidth, edgeFade, height, windward, slip,
                curveAmplitude, curveWavelength, 0, heightVariation, noiseSeed);

        public bool Contains(float x, float z) => x > MinX && x < MaxX && z > MinZ && z < MaxZ;

        public TerrainSample Sample(float x, float z)
        {
            if (!Contains(x, z)) return default;

            double dx = x - cx;
            if (Math.Abs(dx) >= halfWidth) return default;

            CrestOffset(dx, out double offset, out double dOffset);
            return Kind == DuneKind.Single
                ? SampleSingle(dx, z, offset, dOffset)
                : SampleRidge(dx, z, offset, dOffset);
        }

        void CrestOffset(double dx, out double offset, out double dOffset)
        {
            double u = dx / halfWidth;
            offset = hornAmplitude * u * u;
            dOffset = 2 * hornAmplitude * u / halfWidth;
            if (curveAmplitude == 0) return;

            ValueNoise.Fractal1D(curveSeed, dx * curveScale, out double c, out double dc);
            offset += curveAmplitude * c;
            dOffset += curveAmplitude * dc * curveScale;
        }

        TerrainSample SampleRidge(double dx, double z, double offset, double dOffset)
        {
            double ax = Math.Abs(dx);
            double sign = dx >= 0 ? 1 : -1;

            // przekrój w poprzek — pełny w środku, wygaszony na końcach
            double tx = (halfWidth - ax) / edgeFade;
            double px = Smooth.Step(tx);
            double dpx = -Smooth.StepD1(tx) / edgeFade * sign;

            // wysokość zmienna wzdłuż grzbietu
            double hx = height, dhx = 0;
            if (heightVariation > 0)
            {
                double s = curveScale * HeightNoiseScaleFactor;
                ValueNoise.Fractal1D(heightSeed, dx * s, out double v, out double dv);
                hx = height * (1 + heightVariation * v);
                dhx = height * heightVariation * dv * s;
            }

            // przekrój wzdłuż — łagodny podjazd, stromy zjazd
            double d = z - (crestZ + offset);
            if (d <= -windward || d >= slip) return default;
            double pz, dpz;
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

            double h = hx * px * pz;
            double dhdz = hx * px * dpz;
            double dhdx = dhx * px * pz + hx * (dpx * pz - px * dpz * dOffset);
            return new TerrainSample((float)h, (float)dhdx, (float)dhdz);
        }

        TerrainSample SampleSingle(double dx, double z, double offset, double dOffset)
        {
            double u = dx / halfWidth;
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
