using System;
using System.Collections.Generic;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Low poly skała: podzielony ośmiościan rzutowany na sferę, losowo wybrzuszony, spłaszczony od dołu.
    /// Znormalizowana: promień w poziomie ≤ 1, wysokość 1, spód na y = 0 — skalowana w grze do rozmiaru skały.
    /// </summary>
    public static class RockMeshBuilder
    {
        const float SinkBelowGround = 0.25f; // dolna część kuli „schowana” w piasku → płaski spód

        public static MeshData Build(int seed, int subdivisions = 1)
        {
            var rng = new System.Random(seed);
            var (points, faces) = Octahedron();
            for (int i = 0; i < subdivisions; i++) (points, faces) = Subdivide(points, faces);

            // wybrzuszenia: każdy wierzchołek osobno (dzięki temu skała jest nieregularna), rozciągnięcie
            var stretch = new Vector3(Range(rng, 0.8f, 1.35f), Range(rng, 0.65f, 1.05f), Range(rng, 0.8f, 1.35f));
            for (int i = 0; i < points.Count; i++)
            {
                float bump = Range(rng, 0.8f, 1.2f);
                points[i] = Vector3.Scale(points[i].normalized * bump, stretch);
            }

            // „ociosanie”: losowe płaszczyzny ścinają wierzchołki → duże, płaskie, nieregularne ściany (więcej cięć = mniej detalu)
            int cuts = rng.Next(5, 8);
            for (int c = 0; c < cuts; c++)
            {
                var normal = new Vector3(Range(rng, -1f, 1f), Range(rng, -0.2f, 1f), Range(rng, -1f, 1f)).normalized;
                float offset = Range(rng, 0.55f, 0.85f);
                for (int i = 0; i < points.Count; i++)
                {
                    float d = Vector3.Dot(points[i], normal);
                    if (d > offset) points[i] -= (d - offset) * normal;
                }
            }

            float lean = Range(rng, 0.5f, 0.65f);

            // płaski spód i normalizacja: osobno w x i z, żeby model sięgał dokładnie ±1 w obu osiach —
            // wtedy skala modelu odpowiada półosiom elipsy zderzenia (model nie jest węższy niż strefa zderzenia)
            float minY = float.MaxValue, maxY = float.MinValue;
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < points.Count; i++) minY = Math.Min(minY, points[i].y);
            // poziom gruntu: część dolnej połowy kuli pod piaskiem (minY < 0)
            float ground = minY * (1f - SinkBelowGround);
            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                p.y = Math.Max(p.y, ground) - ground;
                points[i] = p;
                maxY = Math.Max(maxY, p.y);
                minX = Math.Min(minX, p.x); maxX = Math.Max(maxX, p.x);
                minZ = Math.Min(minZ, p.z); maxZ = Math.Max(maxZ, p.z);
            }
            // wyśrodkowanie i rozciągnięcie do [-1, 1] w obu osiach (ścięcia mogły zrobić bryłę asymetryczną)
            float cx = 0.5f * (minX + maxX), hx = 0.5f * (maxX - minX);
            float cz = 0.5f * (minZ + maxZ), hz = 0.5f * (maxZ - minZ);
            for (int i = 0; i < points.Count; i++)
                points[i] = new Vector3((points[i].x - cx) / hx, points[i].y / maxY, (points[i].z - cz) / hz);

            // „wyrzeźbione przez wiatr” (ventyfakt): gotowa bryła pochylona z wiatrem (+x) — wspólny kierunek dla wszystkich
            // skał; ścinanie, więc płaskie ściany zostają płaskie. Potem ponownie dokładnie ±1 w osi x (strefa zderzenia).
            float sMinX = float.MaxValue, sMaxX = float.MinValue;
            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                p.x += lean * (p.y - 0.5f);
                points[i] = p;
                sMinX = Math.Min(sMinX, p.x); sMaxX = Math.Max(sMaxX, p.x);
            }
            float scx = 0.5f * (sMinX + sMaxX), shx = 0.5f * (sMaxX - sMinX);
            for (int i = 0; i < points.Count; i++)
                points[i] = new Vector3((points[i].x - scx) / shx, points[i].y, points[i].z);

            return FlatShaded(points, faces);
        }

        static MeshData FlatShaded(List<Vector3> points, List<int[]> faces)
        {
            var center = new Vector3(0f, 0.4f, 0f);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            foreach (var f in faces)
            {
                Vector3 a = points[f[0]], b = points[f[1]], c = points[f[2]];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-10f) continue; // spłaszczone w spodzie
                Vector3 centroid = (a + b + c) / 3f;
                if (Vector3.Dot(normal, centroid - center) < 0f) { (b, c) = (c, b); normal = -normal; }
                normal.Normalize();
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                normals.Add(normal); normals.Add(normal); normals.Add(normal);
            }

            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            return new MeshData { vertices = vertices.ToArray(), normals = normals.ToArray(), triangles = triangles };
        }

        static (List<Vector3>, List<int[]>) Octahedron()
        {
            var p = new List<Vector3>
            {
                Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back
            };
            var f = new List<int[]>
            {
                new[] { 0, 4, 2 }, new[] { 0, 2, 5 }, new[] { 0, 5, 3 }, new[] { 0, 3, 4 },
                new[] { 1, 2, 4 }, new[] { 1, 5, 2 }, new[] { 1, 3, 5 }, new[] { 1, 4, 3 }
            };
            return (p, f);
        }

        static (List<Vector3>, List<int[]>) Subdivide(List<Vector3> points, List<int[]> faces)
        {
            var result = new List<int[]>();
            var midpoints = new Dictionary<long, int>();
            int Mid(int i, int j)
            {
                long key = i < j ? ((long)i << 32) | (uint)j : ((long)j << 32) | (uint)i;
                if (midpoints.TryGetValue(key, out int index)) return index;
                points.Add(((points[i] + points[j]) * 0.5f).normalized);
                return midpoints[key] = points.Count - 1;
            }

            foreach (var f in faces)
            {
                int a = Mid(f[0], f[1]), b = Mid(f[1], f[2]), c = Mid(f[2], f[0]);
                result.Add(new[] { f[0], a, c });
                result.Add(new[] { f[1], b, a });
                result.Add(new[] { f[2], c, b });
                result.Add(new[] { a, b, c });
            }
            return (points, result);
        }

        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
