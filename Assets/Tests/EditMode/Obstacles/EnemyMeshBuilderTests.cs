using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class EnemyMeshBuilderTests
    {
        static void AssertFlatShadedAndConsistent(MeshData[] parts)
        {
            foreach (var m in parts)
            {
                Assert.Greater(m.triangles.Length, 0);
                Assert.AreEqual(m.vertices.Length, m.triangles.Length);
                for (int t = 0; t < m.triangles.Length; t += 3)
                {
                    Vector3 a = m.vertices[t], b = m.vertices[t + 1], c = m.vertices[t + 2];
                    Vector3 face = Vector3.Cross(b - a, c - a).normalized;
                    Assert.Less(Vector3.Distance(face, m.normals[t]), 1e-3f, "normal matches winding");
                }
            }
        }

        // Etap 9g (kształty): zamiast drona z wirnikami i bloku na linie — fasetowany, lewitujący monolit / odłamek
        // z cienkimi świecącymi liniami (czytelny także nocą). Rozmiary względem strefy zderzenia bez zmian.

        [Test]
        public void SmallDrone_IsAFloatingShard_WithAGlowingRing_FitsItsRadius()
        {
            var parts = EnemyMeshBuilder.Drone(radius: 1f);
            AssertFlatShadedAndConsistent(parts);
            Assert.AreEqual(3, parts.Length);

            var v = parts.SelectMany(p => p.vertices).ToArray();
            Assert.LessOrEqual(v.Max(p => Mathf.Sqrt(p.x * p.x + p.z * p.z)), 1.25f, "fits (roughly) the collision radius");
            Assert.LessOrEqual(v.Max(p => Mathf.Abs(p.y)), 1f);
            AssertLightVisibleFromAllSides(parts[2], 0.4f);
        }

        [Test]
        public void SmallDrone_CoversItsRadius_InEveryDirection()
        {
            // dron się obraca, a zderzenie to walec o promieniu radius: w każdym kierunku poziomym bryła sięga co najmniej
            // do promienia (wcześniej tylko do ~0.53 promienia — zderzenie z „niczym”)
            var v = EnemyMeshBuilder.Drone(radius: 1f).SelectMany(p => p.vertices).Where(p => Mathf.Abs(p.y) < 0.2f).ToArray();
            for (int deg = 0; deg < 360; deg += 5)
            {
                var dir = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));
                Assert.GreaterOrEqual(v.Max(p => Vector3.Dot(p, dir)), 0.98f, $"{deg}°");
            }
        }

        [Test]
        public void Monolith_FillsTheCollisionColumn_AndTapersUpwards()
        {
            // promień zderzenia 1.6, model ×1.5, kolumna: 14 m + 2.5 m + 1.6 m
            var parts = EnemyMeshBuilder.HaulerDrone(collisionRadius: 1.6f, visualScale: 1.5f, blockLength: 14f, cableLength: 2.5f);
            AssertFlatShadedAndConsistent(parts);
            Assert.AreEqual(3, parts.Length);

            var v = parts.SelectMany(p => p.vertices).ToArray();
            float column = 14f + 2.5f + 1.6f;
            Assert.AreEqual(0f, v.Min(p => p.y), 1e-3f, "origin at the bottom");
            Assert.AreEqual(column, v.Max(p => p.y), 0.25f, "top of the model ≈ top of the collision column");

            // kolizja = pionowy walec, a dron się obraca: w osiągalnej części (od spodu do 0.6 kolumny) bryła zakrywa walec
            // w KAŻDYM kierunku poziomym — także na płaskich ścianach, nie tylko na krawędziach. Ostrze u dołu płaskie,
            // bo pod blokiem da się przelecieć (inaczej zderzenie z „niczym”).
            // między pierścieniami przekrój zmienia się liniowo → wystarczy sprawdzić każdy pierścień w osiągalnym zakresie
            var levels = parts[0].vertices.Select(p => Mathf.Round(p.y * 100f) / 100f).Distinct()
                .Where(y => y <= column * 0.6f + 0.01f).OrderBy(y => y).ToArray();
            Assert.LessOrEqual(levels.Where(y => y > 1e-3f).Min(), 0.35f, "flat tip");
            Assert.GreaterOrEqual(levels.Max(), column * 0.6f - 0.01f, "a ring at the reachable top");
            foreach (float y in levels.Where(y => y > 1e-3f))
            {
                var ring = parts[0].vertices.Where(p => Mathf.Abs(p.y - y) < 0.01f).ToArray();
                for (int deg = 0; deg < 360; deg += 5)
                {
                    var dir = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));
                    Assert.GreaterOrEqual(ring.Max(p => Vector3.Dot(p, dir)), 1.6f * 1.05f, $"covers the collider at y={y:F1}, {deg}°");
                }
            }

            // obelisk: zwęża się ku górze
            float Width(float y0, float y1) => parts[0].vertices.Where(p => p.y >= y0 && p.y <= y1).Max(p => Mathf.Abs(p.x) + Mathf.Abs(p.z));
            Assert.Less(Width(column * 0.8f, column * 0.9f), Width(column * 0.2f, column * 0.3f) * 0.85f, "tapers upwards");
        }

        [Test]
        public void Monolith_GlowingSeams_RunAlongMostOfItsHeight_SoItIsReadableAtNight()
        {
            var parts = EnemyMeshBuilder.HaulerDrone(1.6f, 1.5f, 14f, 2.5f);
            float column = 14f + 2.5f + 1.6f;
            var light = parts[2].vertices;
            Assert.GreaterOrEqual(light.Max(p => p.y) - light.Min(p => p.y), column * 0.6f, "light lines, not a small lamp");
            AssertLightVisibleFromAllSides(parts[2], 1f);

            // linia na krawędzi +x: wystarczająco gruba, żeby była widoczna z daleka (cienka ginie w nocy)
            var seamPlusX = light.Where(p => p.x > 0.8f && Mathf.Abs(p.z) < 0.5f).ToArray();
            Assert.GreaterOrEqual(seamPlusX.Max(p => p.z) - seamPlusX.Min(p => p.z), 0.12f, "seam thick enough to read at night");
        }

        static void AssertLightVisibleFromAllSides(MeshData light, float minReach)
        {
            var v = light.vertices;
            Assert.Greater(v.Length, 0);
            Assert.GreaterOrEqual(v.Max(p => p.x), minReach, "+x");
            Assert.LessOrEqual(v.Min(p => p.x), -minReach, "-x");
            Assert.GreaterOrEqual(v.Max(p => p.z), minReach, "+z");
            Assert.LessOrEqual(v.Min(p => p.z), -minReach, "-z");
        }

        [Test]
        public void Crawler_IsALeglessShell_HoveringAboveTheGround()
        {
            // bez nóg: skorupa unosi się nad piaskiem, więc drobne nierówności terenu w pasie patrolu nie są widoczne
            // (stopy raz zapadały się w piasek, raz wisiały w powietrzu)
            var parts = EnemyMeshBuilder.Crawler(radius: 1.6f, height: 1.5f);
            AssertFlatShadedAndConsistent(parts);
            Assert.AreEqual(3, parts.Length);

            var v = parts.SelectMany(p => p.vertices).ToArray();
            Assert.GreaterOrEqual(v.Min(p => p.y), 1.5f * 0.3f, "hovers: nothing touches the ground");
            Assert.LessOrEqual(v.Max(p => p.y), 1.5f + 1e-3f, "not taller than its collision height");
            Assert.LessOrEqual(v.Max(p => Mathf.Sqrt(p.x * p.x + p.z * p.z)), 1.6f * 0.95f, "no legs sticking out of the shell");
        }

        [Test]
        public void Crawler_IsALowShell_WithAGlowingSlitAllAround()
        {
            var parts = EnemyMeshBuilder.Crawler(radius: 1.6f, height: 1.5f);
            var shell = parts[0].vertices.Where(p => p.y > 1.5f * 0.3f).ToArray();
            Assert.GreaterOrEqual(shell.Max(p => Mathf.Sqrt(p.x * p.x + p.z * p.z)), 1.6f * 0.75f, "wide, low shell");
            AssertLightVisibleFromAllSides(parts[2], 1.6f * 0.6f);
        }

        [Test]
        public void Shadow_IsFlatDisc_FacingUp()
        {
            var disc = EnemyMeshBuilder.ShadowDisc(radius: 1f, segments: 16);

            Assert.AreEqual(16 * 3, disc.triangles.Length);
            foreach (var n in disc.normals) Assert.Greater(n.y, 0.99f);
            foreach (var p in disc.vertices) Assert.AreEqual(0f, p.y, 1e-6f);
        }
    }
}
