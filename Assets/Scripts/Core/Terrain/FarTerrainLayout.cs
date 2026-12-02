using System;
using System.Collections.Generic;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Układ dalekich chunków terenu (wydmy po bokach świata, mała rozdzielczość): kolumny po obu stronach od krawędzi
    /// szczegółowych chunków do zasięgu mgły. Na styku dalekie chunki lekko zachodzą pod szczegółowe i są minimalnie obniżone
    /// („spódniczka”), żeby różna gęstość siatek nie robiła szczelin.
    /// </summary>
    public static class FarTerrainLayout
    {
        /// <summary>Na jakiej szerokości od wewnętrznej krawędzi dalekiego chunka teren wraca do właściwej wysokości [m].</summary>
        public const float SkirtWidth = 12f;
        /// <summary>O ile obniżona jest wewnętrzna krawędź dalekiego chunka [m].</summary>
        public const float SkirtDepth = 0.8f;

        public readonly struct Span
        {
            public readonly float Min, Max;
            public Span(float min, float max) { Min = min; Max = max; }
        }

        /// <summary>Kolumny (zakresy x) po obu stronach: od <paramref name="innerEdge"/> − zakładka do co najmniej <paramref name="outerEdge"/>.</summary>
        public static List<Span> Columns(float innerEdge, float outerEdge, float chunkWidth, float overlap)
        {
            var spans = new List<Span>();
            if (outerEdge <= innerEdge || chunkWidth <= 0f) return spans;
            float start = innerEdge - Math.Max(0f, overlap);
            int count = (int)Math.Ceiling((outerEdge - start) / chunkWidth);
            for (int i = 0; i < count; i++)
            {
                float a = start + i * chunkWidth, b = a + chunkWidth;
                spans.Add(new Span(a, b));
                spans.Add(new Span(-b, -a));
            }
            return spans;
        }

        /// <summary>Obniżenie terenu dalekiego chunka w odległości <paramref name="fromInnerEdge"/> od jego wewnętrznej krawędzi.</summary>
        public static float SkirtOffset(float fromInnerEdge) =>
            -SkirtDepth * (1f - (float)Smooth.Step(fromInnerEdge / SkirtWidth));
    }
}
