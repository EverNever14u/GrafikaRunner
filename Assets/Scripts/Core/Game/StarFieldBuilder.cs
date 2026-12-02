using System;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>Kopuła gwiazd: małe trójkąty na sferze (głównie nad horyzontem), zwrócone do środka.</summary>
    public static class StarFieldBuilder
    {
        public static MeshData Build(int count, float radius, float starSize, int seed)
        {
            var rng = new System.Random(seed);
            var builder = new LowPolyBuilder();
            for (int i = 0; i < count; i++)
            {
                // równomiernie na górnej półsferze — cała gwiazda nad horyzontem (pod nim jest mgła w kolorze nieba)
                float minY = radius > 0f ? Math.Min(0.5f, 1.5f * starSize / radius) : 0f;
                float y = minY + (1f - minY) * (float)rng.NextDouble();
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float ring = (float)Math.Sqrt(Math.Max(0f, 1f - y * y));
                var dir = new Vector3(ring * (float)Math.Cos(angle), y, ring * (float)Math.Sin(angle));

                // trójkąt w płaszczyźnie stycznej, rozmiar trochę losowy
                var tangent = Vector3.Cross(dir, Math.Abs(dir.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
                var bitangent = Vector3.Cross(dir, tangent);
                float size = starSize * (0.6f + 0.8f * (float)rng.NextDouble());
                Vector3 c = dir * radius;
                builder.Face(-dir,
                    c + tangent * size,
                    c + (-0.5f * tangent + 0.866f * bitangent) * size,
                    c + (-0.5f * tangent - 0.866f * bitangent) * size);
            }
            return builder.ToMeshData();
        }
    }
}
