using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Modele low poly przeciwników w stylu gry (Etap 9g): ciemne, fasetowane, minimalistyczne bryły z cienkimi świecącymi
    /// liniami (jedno ciepłe światło zagrożenia — czytelne także nocą). Każdy zwraca 3 części (submeshe):
    /// korpus, akcent (zwieńczenie / detal), światło (emisja; pulsuje przez BlinkingLight).
    /// </summary>
    public static class EnemyMeshBuilder
    {
        public static readonly string[] PartNames = { "Body", "Accent", "Light" };

        /// <summary>
        /// Mały dron (bez kolumny): lewitujący fasetowany odłamek ze świecącym pierścieniem w pasie. Środek w (0, 0, 0).
        /// </summary>
        public static MeshData[] Drone(float radius)
        {
            var body = new LowPolyBuilder();
            var accent = new LowPolyBuilder();
            var light = new LowPolyBuilder();

            // dron się obraca, a zderzenie to walec o tym promieniu — pierścień w pasie sięga promienia w KAŻDYM kierunku
            // (apotema ośmiokąta = radius), odłamek tuż w nim (wcześniej bryła miała ~0.53 promienia — zderzenie z „niczym”)
            float ring = radius / Mathf.Cos(Mathf.PI / 8f);
            body.Octahedron(Vector3.zero, new Vector3(0.92f, 0.95f, 0.92f) * radius);
            // ciemniejsze „ostrze” u dołu — subtelny detal
            accent.Frustum(Vector3.down * 0.95f * radius, 0f, 0.12f * radius, 0.3f * radius, 4, Mathf.PI / 4f);
            // świecący pierścień w pasie (widoczny z każdej strony)
            light.Frustum(Vector3.down * 0.04f * radius, ring, ring, 0.08f * radius, 8);

            return new[] { body.ToMeshData(), accent.ToMeshData(), light.ToMeshData() };
        }

        /// <summary>
        /// Monolit: lewitujący, fasetowany obelisk wypełniający kolumnę zderzenia drona (początek układu na dole, wierzch ≈
        /// blok + lina + promień zderzenia). Dolna część szersza niż strefa zderzenia, zwęża się ku górze; wzdłuż krawędzi
        /// cienkie świecące linie (część „Light”), zwieńczenie — ostrosłup (część „Accent”).
        /// </summary>
        public static MeshData[] HaulerDrone(float collisionRadius, float visualScale, float blockLength, float cableLength)
        {
            var body = new LowPolyBuilder();
            var accent = new LowPolyBuilder();
            var light = new LowPolyBuilder();

            float height = blockLength + cableLength + collisionRadius;
            const int sides = 4;                                     // romb: krawędź skierowana do kamery — smukła sylwetka
            // Kolizja to pionowy walec, a dron się obraca: środek ŚCIANY (apotema), nie tylko krawędź, musi zakrywać walec
            // w osiągalnej części kolumny (do 0.6 wysokości). Wyżej obelisk zwęża się już swobodnie.
            float apothem = Mathf.Max(collisionRadius * 1.1f, 0.75f * collisionRadius * visualScale);
            float waist = apothem / Mathf.Cos(Mathf.PI / sides);     // promień (do krawędzi) na wysokości 0.6 kolumny
            float radius = waist * 1.2f;                             // u podstawy
            float tip = Mathf.Min(0.3f, height * 0.02f);             // płaskie ostrze — pod blokiem da się przelecieć
            float cap = height * 0.12f;                              // zwieńczenie
            float shaftTop = height - cap;
            float waistY = height * 0.6f;
            float RadiusAt(float y) => y <= waistY
                ? Mathf.Lerp(radius, waist, Mathf.InverseLerp(tip, waistY, y))
                : Mathf.Lerp(waist, waist * 0.6f, Mathf.InverseLerp(waistY, shaftTop, y));

            body.Frustum(Vector3.zero, 0f, radius, tip, sides);
            // trzon w kilku segmentach (fasety na różnych wysokościach) — liniowe zwężenie, krawędzie proste
            float[] rings = { tip, Mathf.Lerp(tip, waistY, 0.4f), waistY, shaftTop };
            for (int i = 0; i < rings.Length - 1; i++)
                body.Frustum(new Vector3(0f, rings[i], 0f), RadiusAt(rings[i]), RadiusAt(rings[i + 1]), rings[i + 1] - rings[i], sides);
            accent.Frustum(new Vector3(0f, shaftTop, 0f), RadiusAt(shaftTop), 0f, cap, sides);

            // świecące linie wzdłuż czterech pionowych krawędzi trzonu (lekko na zewnątrz)
            float seam = Mathf.Max(0.14f, radius * 0.08f); // dość gruba, by z bloomem była widoczna z daleka (nocą)
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 EdgeAt(float y) => dir * (RadiusAt(y) + seam * 0.5f) + Vector3.up * y;
                // dwa odcinki: krawędź łamie się w talii
                foreach (var (y0, y1) in new[] { (tip, waistY), (waistY, shaftTop) })
                {
                    Vector3 from = EdgeAt(y0), to = EdgeAt(y1);
                    light.Box((from + to) * 0.5f, new Vector3(seam, seam, Vector3.Distance(from, to)),
                        Quaternion.LookRotation(to - from, dir));
                }
            }

            var parts = new[] { body.ToMeshData(), accent.ToMeshData(), light.ToMeshData() };
            ClampToGround(parts);
            return parts;
        }

        /// <summary>
        /// Crawler: niska, fasetowana skorupa (sześciokąt) na czterech cienkich nogach, świecąca szczelina dookoła skorupy,
        /// zwieńczenie — płaski ostrosłup. Stopy na y = 0.
        /// </summary>
        public static MeshData[] Crawler(float radius, float height)
        {
            var body = new LowPolyBuilder();
            var accent = new LowPolyBuilder();
            var light = new LowPolyBuilder();

            float shellBottom = height * 0.35f, shellHeight = height * 0.38f;
            float shellRadius = radius * 0.8f, shellTopRadius = radius * 0.45f;
            body.Frustum(new Vector3(0f, shellBottom, 0f), shellRadius, shellTopRadius, shellHeight, 6);
            accent.Frustum(new Vector3(0f, shellBottom + shellHeight, 0f), shellTopRadius, 0f, height * 0.22f, 6);
            // świecąca szczelina wokół dolnej krawędzi skorupy
            light.Frustum(new Vector3(0f, shellBottom - height * 0.03f, 0f), shellRadius * 1.03f, shellRadius * 1.03f,
                height * 0.05f, 6);

            // cztery cienkie, skośne nogi
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
                Vector3 hip = dir * radius * 0.55f + Vector3.up * shellBottom;
                Vector3 foot = dir * radius * 1.0f;
                var legRotation = Quaternion.LookRotation(foot - hip, Vector3.up);
                body.Box((hip + foot) * 0.5f, new Vector3(0.07f * radius, 0.07f * radius, Vector3.Distance(hip, foot)), legRotation);
            }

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

        /// <summary>Najniższy punkt modelu na y = 0 (np. końce nóg, ostrze monolitu).</summary>
        static void ClampToGround(MeshData[] parts)
        {
            float minY = float.MaxValue;
            foreach (var p in parts) foreach (var v in p.vertices) minY = Mathf.Min(minY, v.y);
            foreach (var p in parts)
                for (int i = 0; i < p.vertices.Length; i++) p.vertices[i].y -= minY;
        }
    }
}
