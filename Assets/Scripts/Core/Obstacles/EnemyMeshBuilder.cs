using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Modele low poly przeciwników. Każdy zwraca 3 części (submeshe): korpus, akcent (kolor ostrzegawczy), światło (emisja).
    /// </summary>
    public static class EnemyMeshBuilder
    {
        public static readonly string[] PartNames = { "Body", "Accent", "Light" };

        /// <summary>Dron: spłaszczony ośmiościan, 4 ramiona z wirnikami, światło pod spodem. Środek w (0, 0, 0).</summary>
        public static MeshData[] Drone(float radius)
        {
            var body = new LowPolyBuilder();
            var accent = new LowPolyBuilder();
            var light = new LowPolyBuilder();

            body.Octahedron(Vector3.zero, new Vector3(0.55f, 0.32f, 0.55f) * radius);
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + i * 90f;
                var rotation = Quaternion.Euler(0f, angle, 0f);
                Vector3 dir = rotation * Vector3.forward;
                body.Box(dir * 0.45f * radius, new Vector3(0.12f, 0.08f, 0.5f) * radius, rotation);
                accent.Prism(dir * 0.78f * radius + Vector3.up * 0.04f * radius, 0.2f * radius, 0.05f * radius, 6);
            }
            light.Octahedron(Vector3.down * 0.3f * radius, new Vector3(0.14f, 0.14f, 0.14f) * radius);

            return new[] { body.ToMeshData(), accent.ToMeshData(), light.ToMeshData() };
        }

        /// <summary>Crawler: sześciokątny korpus na 6 nogach, pas ostrzegawczy, światło na grzbiecie. Stopy na y = 0.</summary>
        public static MeshData[] Crawler(float radius, float height)
        {
            var body = new LowPolyBuilder();
            var accent = new LowPolyBuilder();
            var light = new LowPolyBuilder();

            float bodyBottom = height * 0.35f, bodyHeight = height * 0.38f;
            body.Prism(new Vector3(0f, bodyBottom, 0f), radius * 0.72f, bodyHeight, 6, Mathf.PI / 6f);
            accent.Prism(new Vector3(0f, bodyBottom + bodyHeight, 0f), radius * 0.55f, height * 0.08f, 6, Mathf.PI / 6f);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                var rotation = Quaternion.Euler(0f, angle, 0f);
                Vector3 dir = rotation * Vector3.forward;
                // noga: skośna belka od korpusu do ziemi
                Vector3 hip = dir * radius * 0.6f + Vector3.up * bodyBottom;
                Vector3 foot = dir * radius * 0.95f;
                Vector3 mid = (hip + foot) * 0.5f;
                float length = Vector3.Distance(hip, foot);
                var legRotation = Quaternion.LookRotation(foot - hip, Vector3.up);
                body.Box(mid, new Vector3(0.14f * radius, 0.14f * radius, length), legRotation);
            }
            light.Prism(new Vector3(0f, bodyBottom + bodyHeight + height * 0.08f, 0f), radius * 0.16f, height * 0.12f, 6);

            var parts = new[] { body.ToMeshData(), accent.ToMeshData(), light.ToMeshData() };
            ClampToGround(parts);
            return parts;
        }

        /// <summary>Płaski krąg (cień drona na piasku), normalne w górę.</summary>
        public static MeshData ShadowDisc(float radius, int segments)
        {
            var builder = new LowPolyBuilder();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                builder.Face(Vector3.up, Vector3.zero,
                    new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius),
                    new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius));
            }
            return builder.ToMeshData();
        }

        /// <summary>Końce nóg mogą lekko schodzić pod ziemię (grubość belki) — przesuwamy model, by stopy były na y = 0.</summary>
        static void ClampToGround(MeshData[] parts)
        {
            float minY = float.MaxValue;
            foreach (var p in parts) foreach (var v in p.vertices) minY = Mathf.Min(minY, v.y);
            foreach (var p in parts)
                for (int i = 0; i < p.vertices.Length; i++) p.vertices[i].y -= minY;
        }
    }
}
