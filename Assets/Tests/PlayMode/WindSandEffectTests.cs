using System.Collections;
using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Game;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.Game;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class WindSandEffectTests
    {
        class NoInput : IPlayerInputSource
        {
            public PlayerInput Read() => new PlayerInput(0f);
        }

        GameObject terrainGo, playerGo, windGo;
        TerrainGenerator terrain;
        PlayerController player;
        WindSandEffect wind;

        [SetUp]
        public void SetUp()
        {
            terrainGo = new GameObject("Terrain");
            terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(4);

            playerGo = new GameObject("PlayerShip");
            player = playerGo.AddComponent<PlayerController>();
            player.SetInputSource(new NoInput());
            player.Initialize(terrain);
            player.SetHeld(true); // statek stoi — łatwiej sprawdzić miejsca

            windGo = new GameObject("WindSand");
            wind = windGo.AddComponent<WindSandEffect>();
            wind.Bind(terrain, player);
            wind.BuildDefault(null);
            // testy wyglądu: wiatr zawsze (puste okno); okno czasu sprawdzają testy Window_*
            wind.Settings.windStart = 0f;
            wind.Settings.windEnd = 0f;
            wind.TimeOverride = 0f; // testy wyglądu jak w trakcie przejazdu (statek stoi, ale to nie menu)
        }

        [UnityTest]
        public IEnumerator Menu_FaintWind_ThatDisappearsWhenTheRunStarts()
        {
            wind.Settings.windStart = 111f;
            wind.Settings.windEnd = 145f;
            wind.Settings.windMenuStreaksPerSecond = 3f; // trochę więcej niż w grze, żeby test miał co sprawdzić
            wind.TimeOverride = null; // prawdziwy ekran startowy: statek czeka (IsHeld)
            yield return null;
            ClearAll(); // ziarenka z klatki przed przełączeniem na menu
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(wind.InMenu);
            Assert.AreEqual(0, wind.SandGusts.particleCount + wind.SandVeils.particleCount, "only the thin lines in the menu");
            var streaks = Read(wind.WindStreaks, out int sn);
            Assert.That(sn, Is.InRange(1, 12), "just a few lines");
            var nose = WindSand.MenuWindDirection(playerGo.transform.forward);
            float shipZ = player.State.Z;
            int behind = 0;
            for (int i = 0; i < sn; i++)
            {
                var v = streaks[i].velocity;
                Assert.Greater(Vector3.Dot(new Vector3(v.x, 0f, v.z).normalized, nose), 0.99f, "blowing where the ship points");
                if (streaks[i].position.z < shipZ) behind++;
            }
            Assert.Greater(behind, 0, "around the ship (the menu camera looks at it from the side), not only far ahead");

            player.SetHeld(false); // start przejazdu
            yield return null;
            Assert.AreEqual(0f, wind.CurrentWindow, "no wind once the run starts (until the drop)");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0, wind.SandGusts.particleCount + wind.WindStreaks.particleCount + wind.SandVeils.particleCount,
                "the menu wind is gone");
        }

        void UseWindow(float time)
        {
            wind.Settings.windStart = 111f;
            wind.Settings.windEnd = 145f;
            wind.TimeOverride = time;
        }

        [UnityTest]
        public IEnumerator Window_NoWind_BeforeTheDrop_OrInTheMenu()
        {
            UseWindow(60f);
            yield return null;
            ClearAll(); // ziarenka z klatki przed ustawieniem okna (SetUp włącza wiatr na stałe)
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0f, wind.CurrentWindow);
            Assert.AreEqual(0, wind.SandGusts.particleCount + wind.WindStreaks.particleCount + wind.SandVeils.particleCount,
                "nothing at all before 1:51");
        }

        [UnityTest]
        public IEnumerator Window_WindBlows_Between151And225()
        {
            UseWindow(128f);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1f, wind.CurrentWindow, 1e-4f);
            Assert.Greater(wind.WindStreaks.particleCount, 10);
            Assert.Greater(wind.SandGusts.particleCount, 5);
        }

        [UnityTest]
        public IEnumerator Window_AfterTheEnd_EverythingIsGoneQuickly()
        {
            UseWindow(128f);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(wind.SandVeils.particleCount, 0);

            wind.TimeOverride = 146f; // po 2:25
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, wind.SandVeils.particleCount, "even the long-lived veils (up to 8 s) dissolve within a second");

            // wstęgi i smugi: cząsteczka żyje, dopóki jej ślad (Trails) nie dogaśnie — ok. 1 s
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, wind.SandGusts.particleCount + wind.WindStreaks.particleCount, "trails faded out too — nothing left");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(windGo);
            Object.Destroy(playerGo);
            Object.Destroy(terrainGo);
        }

        void ClearAll()
        {
            wind.SandGusts.Clear();
            wind.WindStreaks.Clear();
            wind.SandVeils.Clear();
        }

        static ParticleSystem.Particle[] Read(ParticleSystem ps, out int n)
        {
            var buffer = new ParticleSystem.Particle[ps.main.maxParticles];
            n = ps.GetParticles(buffer);
            return buffer;
        }

        [UnityTest]
        public IEnumerator Gusts_LiftSandFromRandomPatches_AheadOfTheShip()
        {
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(wind.Settings.gustPatches, wind.Patches.Count, "the set number of patches at a time");
            foreach (var patch in wind.Patches)
            {
                Assert.Greater(patch.Center.y, player.State.Z, "ahead of the ship");
                Assert.Less(patch.Center.y, player.State.Z + wind.Settings.gustRange + 1f);
            }
            Assert.Greater(wind.Patches.Select(q => Mathf.Round(q.Center.x / 8f)).Distinct().Count(), 2, "scattered, not in a row");

            var particles = Read(wind.SandGusts, out int n);
            Assert.Greater(n, 10, "visible gusts");
            int low = 0;
            for (int i = 0; i < n; i++)
            {
                var p = particles[i].position;
                float above = p.y - terrain.Surface.Height(p.x, p.z);
                if (above > -0.1f && above < 8f) low++;
            }
            Assert.Greater(low, n * 0.85f, "low over the sand — lifted, not fountains");
        }

        [UnityTest]
        public IEnumerator Gusts_ComeAndGo_PatchesMoveOn()
        {
            yield return new WaitForSeconds(0.3f);
            var first = wind.Patches.Select(q => q.Center).ToList();
            yield return new WaitForSeconds(wind.Settings.gustPatchLifetimeMax + 0.5f);
            var later = wind.Patches.Select(q => q.Center).ToList();
            Assert.That(later.All(c => !first.Contains(c)), "every patch has died out and moved somewhere else");
        }

        [UnityTest]
        public IEnumerator Gusts_AreRibbons_BentByTurbulence()
        {
            yield return null;
            Assert.IsTrue(wind.SandGusts.trails.enabled, "each grain trails a long ribbon");
            Assert.IsTrue(wind.SandGusts.noise.enabled, "wind turbulence bends the ribbons");
            Assert.IsNotNull(wind.SandGusts.GetComponent<ParticleSystemRenderer>().trailMaterial);
        }

        [UnityTest]
        public IEnumerator WindStreaks_FlyThroughTheAir_AroundTheShip()
        {
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(wind.WindStreaks.trails.enabled, "long thin lines");
            var particles = Read(wind.WindStreaks, out int n);
            Assert.Greater(n, 15);
            var ship = player.State;
            int inTheAir = 0;
            for (int i = 0; i < n; i++)
            {
                var p = particles[i].position;
                float above = p.y - terrain.Surface.Height(p.x, p.z);
                if (above > 0.2f && above < wind.Settings.windStreakHeightMax + 3f) inTheAir++;
                Assert.Less(Mathf.Abs(p.x - ship.X), 80f, "around the ship");
            }
            Assert.Greater(inTheAir, n * 0.85f, "above the sand, below the sky");
        }

        [UnityTest]
        public IEnumerator SandVeils_AreBigSoftClouds_RollingOverTheSand()
        {
            yield return new WaitForSeconds(1.5f);
            var particles = Read(wind.SandVeils, out int n);
            Assert.Greater(n, 3);
            for (int i = 0; i < n; i++)
            {
                var p = particles[i];
                Assert.GreaterOrEqual(p.startSize, wind.Settings.sandVeilSizeMin - 1e-3f, "big");
                Assert.LessOrEqual(p.startColor.a / 255f, wind.Settings.sandVeilAlpha + 0.01f, "barely opaque — a haze, not a blob");
                float above = p.position.y - terrain.Surface.Height(p.position.x, p.position.z);
                Assert.That(above, Is.InRange(0f, p.startSize), "low over the sand");
            }
        }

        [UnityTest]
        public IEnumerator Intensity_Zero_EmitsNothing()
        {
            wind.Settings.windSandIntensity = 0f;
            yield return null;
            ClearAll();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, wind.SandGusts.particleCount);
            Assert.AreEqual(0, wind.WindStreaks.particleCount);
            Assert.AreEqual(0, wind.SandVeils.particleCount);
            wind.Settings.windSandIntensity = 1f;
        }

        [UnityTest]
        public IEnumerator Sand_IsBrighterThanTheGround_SoItIsVisible()
        {
            yield return new WaitForSeconds(0.2f);
            var c = wind.CurrentColor;
            var lit = wind.LitSand;
            Assert.Greater(c.r + c.g + c.b, lit.r + lit.g + lit.b);
        }

        [UnityTest]
        public IEnumerator Switches_TurnEachEffectOff()
        {
            wind.Settings.sandGustsEnabled = false;
            wind.Settings.windStreaksEnabled = false;
            wind.Settings.sandVeilsEnabled = false;
            yield return null;
            ClearAll();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, wind.SandGusts.particleCount, "nothing new is emitted");
            Assert.AreEqual(0, wind.WindStreaks.particleCount);
            Assert.AreEqual(0, wind.SandVeils.particleCount);
            wind.Settings.sandGustsEnabled = true;
            wind.Settings.windStreaksEnabled = true;
            wind.Settings.sandVeilsEnabled = true;
        }
    }
}
