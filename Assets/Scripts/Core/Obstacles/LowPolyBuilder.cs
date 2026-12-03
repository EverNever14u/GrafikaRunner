using System.Collections.Generic;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Pomocnik do składania modeli low poly z płaskich ścian: płaskie cieniowanie (osobne wierzchołki na trójkąt),
    /// kierunek ściany wynika z wektora „na zewnątrz”, więc normalne zawsze wskazują poprawną stronę.
    /// </summary>
    public class LowPolyBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();

        public void Face(Vector3 outward, params Vector3[] polygon)
        {
            for (int i = 1; i < polygon.Length - 1; i++) Triangle(outward, polygon[0], polygon[i], polygon[i + 1]);
        }

        /// <summary>Wielokąt wypukły — kierunek ściany od środka bryły <paramref name="center"/>.</summary>
        public void FaceAwayFrom(Vector3 center, params Vector3[] polygon)
        {
            Vector3 centroid = Vector3.zero;
            foreach (var p in polygon) centroid += p;
            Face(centroid / polygon.Length - center, polygon);
        }

        /// <summary>Prostopadłościan (opcjonalnie obrócony).</summary>
        public void Box(Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var local = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                c[i] = center + rotation * local;
            }
            FaceAwayFrom(center, c[0], c[1], c[3], c[2]); // -z
            FaceAwayFrom(center, c[4], c[5], c[7], c[6]); // +z
            FaceAwayFrom(center, c[0], c[2], c[6], c[4]); // -x
            FaceAwayFrom(center, c[1], c[3], c[7], c[5]); // +x
            FaceAwayFrom(center, c[0], c[1], c[5], c[4]); // -y
            FaceAwayFrom(center, c[2], c[3], c[7], c[6]); // +y
        }

        /// <summary>Graniastosłup o podstawie n-kąta foremnego, oś pionowa (y).</summary>
        public void Prism(Vector3 baseCenter, float radius, float height, int sides, float angleOffset = 0f)
        {
            var bottom = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = angleOffset + i * Mathf.PI * 2f / sides;
                var offset = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                bottom[i] = baseCenter + offset;
                top[i] = baseCenter + offset + Vector3.up * height;
            }
            Vector3 center = baseCenter + Vector3.up * height * 0.5f;
            Face(Vector3.down, bottom);
            Face(Vector3.up, top);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                FaceAwayFrom(center, bottom[i], bottom[j], top[j], top[i]);
            }
        }

        /// <summary>
        /// Ścięty ostrosłup o podstawie n-kąta foremnego, oś pionowa (y): promień zmienia się od <paramref name="bottomRadius"/>
        /// do <paramref name="topRadius"/>. Promień 0 = czubek (ostrosłup ostrzem w dół lub w górę).
        /// </summary>
        public void Frustum(Vector3 baseCenter, float bottomRadius, float topRadius, float height, int sides, float angleOffset = 0f)
        {
            const float eps = 1e-5f;
            var bottom = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = angleOffset + i * Mathf.PI * 2f / sides;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bottom[i] = baseCenter + dir * bottomRadius;
                top[i] = baseCenter + dir * topRadius + Vector3.up * height;
            }
            Vector3 center = baseCenter + Vector3.up * height * 0.5f;
            if (bottomRadius > eps) Face(Vector3.down, bottom);
            if (topRadius > eps) Face(Vector3.up, top);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (bottomRadius <= eps) FaceAwayFrom(center, baseCenter, top[j], top[i]);
                else if (topRadius <= eps) FaceAwayFrom(center, bottom[i], bottom[j], top[i]);
                else FaceAwayFrom(center, bottom[i], bottom[j], top[j], top[i]);
            }
        }

        /// <summary>Ośmiościan (spłaszczony wg <paramref name="scale"/>).</summary>
        public void Octahedron(Vector3 center, Vector3 scale)
        {
            Vector3 up = center + Vector3.up * scale.y, down = center + Vector3.down * scale.y;
            Vector3 r = center + Vector3.right * scale.x, l = center + Vector3.left * scale.x;
            Vector3 f = center + Vector3.forward * scale.z, b = center + Vector3.back * scale.z;
            foreach (var pole in new[] { up, down })
            {
                FaceAwayFrom(center, pole, r, f);
                FaceAwayFrom(center, pole, f, l);
                FaceAwayFrom(center, pole, l, b);
                FaceAwayFrom(center, pole, b, r);
            }
        }

        void Triangle(Vector3 outward, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(normal, outward) < 0f) { (b, c) = (c, b); normal = -normal; }
            normal.Normalize();
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
        }

        public MeshData ToMeshData()
        {
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            return new MeshData { vertices = vertices.ToArray(), normals = normals.ToArray(), triangles = triangles };
        }
    }
}
