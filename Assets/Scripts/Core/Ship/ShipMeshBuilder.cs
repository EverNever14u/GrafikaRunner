using System;
using System.Collections.Generic;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Ship
{
    /// <summary>Części statku — każda dostaje własny materiał (submesh) — oraz punkty charakterystyczne (prawa strona).</summary>
    public class ShipMeshParts
    {
        public MeshData Hull;
        public MeshData Accent;
        public MeshData Canopy;
        public MeshData Engines;

        /// <summary>Środki dysz silników (np. do cząsteczek / smug).</summary>
        public Vector3[] EngineNozzles;

        /// <summary>Krawędź końca prawego skrzydła (górna powierzchnia): przód i tył.</summary>
        public Vector3 WingTipFront, WingTipBack;

        /// <summary>Prawy statecznik: podstawa (na krawędzi końca skrzydła) i wierzchołek.</summary>
        public Vector3 FinBaseFront, FinBaseBack, FinTip;

        public MeshData[] All => new[] { Hull, Accent, Canopy, Engines };

        public static readonly string[] PartNames = { "Hull", "Accent", "Canopy", "Engines" };
    }

    /// <summary>
    /// Proceduralny statek low poly (smukły ścigacz hover): wąski, płaski kadłub, skrzydła z wysokimi statecznikami
    /// osadzonymi na końcach, kabina i dwie dysze. Dziób w +z, spód na y = 0, symetria względem x = 0.
    /// Każda ściana jest definiowana raz dla prawej połowy i odbijana; kierunek ściany (winding)
    /// wynika z podanego wektora „na zewnątrz”, więc normalne zawsze wskazują poprawną stronę.
    /// Siatka jest „wypiekana” do zwykłego modelu w projekcie (menu Tools → To The Stars → Bake Ship Model).
    /// </summary>
    public static class ShipMeshBuilder
    {
        // --- punkty kształtu (prawa połowa) ---
        static readonly Vector3 WingRootFront = V(0.56f, 0.34f, 0.20f);
        static readonly Vector3 WingRootBack = V(0.48f, 0.35f, -1.35f);
        static readonly Vector3 WingTipBackPoint = V(1.65f, 0.28f, -1.60f);
        static readonly Vector3 WingTipFrontPoint = V(1.50f, 0.29f, -0.95f); // mocno odchylona krawędź natarcia — sylwetka grotu
        const float WingThickness = 0.06f;
        const float FinHeight = 0.38f;  // niskie, subtelne stateczniki
        const float FinSweep = 0.45f;
        const float FinHalfThickness = 0.025f;

        public static ShipMeshParts Build(float scale = 1f)
        {
            if (scale <= 0f) throw new ArgumentException("scale must be > 0");

            var hull = new Accumulator(scale);
            var accent = new Accumulator(scale);
            var canopy = new Accumulator(scale);
            var engines = new Accumulator(scale);

            BuildHull(hull);
            BuildWings(accent, out Vector3 finFront, out Vector3 finBack, out Vector3 finTip);
            BuildCanopy(canopy);
            var nozzles = BuildEngines(hull, engines, scale);

            return new ShipMeshParts
            {
                Hull = hull.ToMeshData(),
                Accent = accent.ToMeshData(),
                Canopy = canopy.ToMeshData(),
                Engines = engines.ToMeshData(),
                EngineNozzles = nozzles,
                WingTipFront = WingTipFrontPoint * scale,
                WingTipBack = WingTipBackPoint * scale,
                FinBaseFront = finFront * scale,
                FinBaseBack = finBack * scale,
                FinTip = finTip * scale
            };
        }

        // ---------- kadłub (wąski i płaski) ----------

        static void BuildHull(Accumulator a)
        {
            var N = V(0.00f, 0.32f, 2.75f);   // czubek dziobu (długi, ostry)
            var Tn = V(0.00f, 0.46f, 1.30f);  // grzbiet — przód
            var Tc = V(0.00f, 0.62f, -0.10f); // grzbiet — środek
            var Tb = V(0.00f, 0.55f, -1.70f); // grzbiet — tył
            var Bn = V(0.00f, 0.12f, 1.35f);  // spód — przód
            var Bc = V(0.00f, 0.06f, 0.00f);  // spód — środek
            var Bb = V(0.00f, 0.14f, -1.70f); // spód — tył
            var S1 = V(0.30f, 0.28f, 1.30f);  // burta — przód
            var S2 = V(0.60f, 0.32f, 0.00f);  // burta — najszersze miejsce
            var S3 = V(0.52f, 0.32f, -1.70f); // burta — tył
            var U1 = V(0.18f, 0.44f, 1.25f);  // bark — przód
            var U2 = V(0.40f, 0.58f, -0.10f); // bark — środek
            var U3 = V(0.34f, 0.52f, -1.70f); // bark — tył

            a.Mirrored(V(0.3f, 1f, 0.5f), N, Tn, U1);
            a.Mirrored(V(1f, 0.5f, 0.5f), N, U1, S1);
            a.Mirrored(V(0.5f, -1f, 0.5f), N, S1, Bn);
            a.Mirrored(V(0.2f, 1f, 0f), Tn, Tc, U2, U1);
            a.Mirrored(V(1f, 0.6f, 0f), U1, U2, S2, S1);
            a.Mirrored(V(0.6f, -1f, 0f), S1, S2, Bc, Bn);
            a.Mirrored(V(0.2f, 1f, -0.2f), Tc, Tb, U3, U2);
            a.Mirrored(V(1f, 0.5f, 0f), U2, U3, S3, S2);
            a.Mirrored(V(0.5f, -1f, 0f), S2, S3, Bb, Bc);
            a.Mirrored(V(0f, 0f, -1f), Tb, U3, S3, Bb);
        }

        // ---------- skrzydła i stateczniki (kolor akcentu) ----------

        static void BuildWings(Accumulator a, out Vector3 finFront, out Vector3 finBack, out Vector3 finTip)
        {
            Vector3 W1 = WingRootFront, W2 = WingRootBack, W3 = WingTipBackPoint, W4 = WingTipFrontPoint;
            Vector3 down = V(0f, -WingThickness, 0f);
            Vector3 W1b = W1 + down, W2b = W2 + down, W3b = W3 + down, W4b = W4 + down;

            a.Mirrored(V(0f, 1f, 0f), W1, W2, W3, W4);
            a.Mirrored(V(0f, -1f, 0f), W1b, W4b, W3b, W2b);
            a.Mirrored(V(0.3f, 0f, 1f), W1, W4, W4b, W1b);
            a.Mirrored(V(1f, 0f, 0f), W4, W3, W3b, W4b);
            a.Mirrored(V(0f, 0f, -1f), W3, W2, W2b, W3b);

            // statecznik: cienki klin stojący na krawędzi końca skrzydła, odchylony do tyłu
            finFront = Vector3.Lerp(W4, W3, 0.08f);
            finBack = Vector3.Lerp(W4, W3, 0.97f);
            finTip = finBack + V(0.04f, FinHeight, -FinSweep);

            Vector3 t = V(FinHalfThickness, 0f, 0f);
            Vector3 F1o = finFront + t, F2o = finBack + t, F3o = finTip + t;
            Vector3 F1i = finFront - t, F2i = finBack - t, F3i = finTip - t;

            a.Mirrored(V(1f, 0f, 0f), F1o, F2o, F3o);
            a.Mirrored(V(-1f, 0f, 0f), F1i, F2i, F3i);
            a.Mirrored(V(0f, 0.6f, 1f), F1o, F3o, F3i, F1i);   // krawędź natarcia
            a.Mirrored(V(0f, 0f, -1f), F2o, F2i, F3i, F3o);    // krawędź spływu
        }

        // ---------- kabina ----------

        static void BuildCanopy(Accumulator a)
        {
            var Cf = V(0.00f, 0.52f, 0.85f);
            var Ct = V(0.00f, 0.86f, -0.10f);
            var Cb = V(0.00f, 0.68f, -0.80f);
            var Cs1 = V(0.20f, 0.55f, 0.20f);
            var Cs2 = V(0.22f, 0.60f, -0.60f);

            a.Mirrored(V(0.3f, 1f, 0.4f), Cf, Ct, Cs1);
            a.Mirrored(V(1f, 1f, 0f), Ct, Cs2, Cs1);
            a.Mirrored(V(0.3f, 1f, -0.5f), Ct, Cb, Cs2);
        }

        // ---------- silniki: obudowa (kadłub) + świecące dysze ----------

        static Vector3[] BuildEngines(Accumulator hull, Accumulator glow, float scale)
        {
            const int sides = 6;
            const float radius = 0.15f;
            var center = V(0.30f, 0.33f, 0f);
            const float zFront = -1.30f, zBack = -1.76f;

            var front = new Vector3[sides];
            var back = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / sides;
                var offset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                front[i] = center + offset + V(0f, 0f, zFront);
                back[i] = center + offset + V(0f, 0f, zBack);
            }

            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Vector3 outward = (front[i] + front[j]) * 0.5f - (center + V(0f, 0f, zFront));
                hull.Mirrored(outward, front[i], front[j], back[j], back[i]);
            }
            glow.Mirrored(V(0f, 0f, -1f), back);

            var nozzle = center + V(0f, 0f, zBack);
            return new[] { nozzle * scale, new Vector3(-nozzle.x, nozzle.y, nozzle.z) * scale };
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Zbiera trójkąty z płaskim cieniowaniem; ściany wielokątne są dzielone wachlarzem.</summary>
        class Accumulator
        {
            readonly float scale;
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();

            public Accumulator(float scale) => this.scale = scale;

            /// <summary>Dodaje ścianę (prawa połowa) i jej lustrzane odbicie względem x = 0.</summary>
            public void Mirrored(Vector3 outward, params Vector3[] polygon)
            {
                Face(outward, polygon);
                var mirrored = new Vector3[polygon.Length];
                for (int i = 0; i < polygon.Length; i++) mirrored[i] = Mirror(polygon[i]);
                Face(Mirror(outward), mirrored);
            }

            void Face(Vector3 outward, Vector3[] polygon)
            {
                for (int i = 1; i < polygon.Length - 1; i++)
                    Triangle(outward, polygon[0], polygon[i], polygon[i + 1]);
            }

            void Triangle(Vector3 outward, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-12f) return; // zdegenerowany
                if (Vector3.Dot(normal, outward) < 0f)
                {
                    (b, c) = (c, b);
                    normal = -normal;
                }
                normal.Normalize();
                vertices.Add(a * scale); vertices.Add(b * scale); vertices.Add(c * scale);
                normals.Add(normal); normals.Add(normal); normals.Add(normal);
            }

            static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);

            public MeshData ToMeshData()
            {
                var triangles = new int[vertices.Count];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
                return new MeshData { vertices = vertices.ToArray(), normals = normals.ToArray(), triangles = triangles };
            }
        }
    }
}
