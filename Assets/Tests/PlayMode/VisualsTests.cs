using System.Collections;
using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.Game;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Ship;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class VisualsTests
    {
        class ScriptedInput : IPlayerInputSource
        {
            public int Dash;
            public PlayerInput Read()
            {
                var input = new PlayerInput(0f, false, Dash);
                Dash = 0;
                return input;
            }
        }

        GameObject terrainGo, playerGo, sunGo, flowGo;
        TerrainGenerator terrain;
        PlayerController player;
        ScriptedInput input;
        Light sun;
        Material originalSkybox;

        [SetUp]
        public void SetUp()
        {
            originalSkybox = RenderSettings.skybox;
            terrainGo = new GameObject("Terrain");
            terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(9);

            playerGo = new GameObject("PlayerShip");
            player = playerGo.AddComponent<PlayerController>();
            input = new ScriptedInput();
            player.SetInputSource(input);
            player.Initialize(terrain);

            sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in new[] { flowGo, playerGo, terrainGo, sunGo, GameObject.Find("Stars"), GameObject.Find("Moon") })
                if (go != null) Object.Destroy(go);
            RenderSettings.skybox = originalSkybox;
        }

        DayCycleDirector CreateDayCycle()
        {
            flowGo = new GameObject("GameFlow");
            flowGo.SetActive(false);
            var day = flowGo.AddComponent<DayCycleDirector>();
            var so = typeof(DayCycleDirector).GetField("sun", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            so.SetValue(day, sun);
            flowGo.SetActive(true);
            return day;
        }

        [UnityTest]
        public IEnumerator Fog_GoesBackToNormal_AfterBothDrops()
        {
            var day = CreateDayCycle();
            var s = day.Settings;
            s.fogStart = 0f; s.fogEnd = 600f; s.sunHorizonTime = 52f; s.fogSunriseEnd = 180f;
            s.windStart = 111f; s.windEnd = 145f; s.fogWindEnd = 280f;

            float At(float t) { day.TimeOverride = t; return RenderSettings.fogEndDistance; }
            day.TimeOverride = 20f;
            yield return null;
            Assert.AreEqual(600f, RenderSettings.fogEndDistance, 0.5f, "thin fog at night");
            At(52f); yield return null;
            Assert.AreEqual(180f, RenderSettings.fogEndDistance, 0.5f, "thick at the sunrise drop");
            At(90f); yield return null;
            Assert.AreEqual(600f, RenderSettings.fogEndDistance, 0.5f, "back to normal after the sunrise");
            At(130f); yield return null;
            Assert.AreEqual(280f, RenderSettings.fogEndDistance, 0.5f, "thicker during the wind");
            At(160f); yield return null;
            Assert.AreEqual(600f, RenderSettings.fogEndDistance, 0.5f, "back to normal after the wind");
            Assert.AreEqual(0f, RenderSettings.fogStartDistance, 0.5f, "still starts at the ship");
        }

        [UnityTest]
        public IEnumerator Run_StartsAtNight_WithStarsAndFog()
        {
            var day = CreateDayCycle();
            day.TimeOverride = 0f;
            yield return null;

            Assert.Less(Vector3.Dot(sun.transform.forward, Vector3.down), 0f, "sun below the horizon (shines upwards)");
            Assert.IsTrue(day.Stars.IsVisible, "stars at night");
            Assert.IsTrue(RenderSettings.fog, "fog hides the edge of the world");
            Assert.AreEqual(FogMode.Linear, RenderSettings.fogMode);
            Assert.Greater(RenderSettings.fogEndDistance, RenderSettings.fogStartDistance);
        }

        [UnityTest]
        public IEnumerator Shadows_ReachAsFarAsTheFog_AndTheAssetIsRestoredAfterwards()
        {
            var urp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset;
            Assert.IsNotNull(urp, "URP active");
            float before = urp.shadowDistance;
            int cascadesBefore = urp.shadowCascadeCount;

            var day = CreateDayCycle();
            yield return null;
            float expected = ToTheStars.Core.Game.ShadowModel.Distance(day.Settings);
            Assert.AreEqual(expected, urp.shadowDistance, 1e-3f, "dune shadows don't end before the fog does");
            Assert.AreEqual(4, urp.shadowCascadeCount);
            Vector3 split = ToTheStars.Core.Game.ShadowModel.CascadeSplits(expected, day.Settings.shadowNearCascade);
            Assert.AreEqual(split.x, urp.cascade4Split.x, 1e-4f);

            Object.Destroy(flowGo);
            flowGo = null;
            yield return null;
            Assert.AreEqual(before, urp.shadowDistance, 1e-3f, "play mode must not change the project's URP asset");
            Assert.AreEqual(cascadesBefore, urp.shadowCascadeCount);
        }

        [UnityTest]
        public IEnumerator Streaming_ReachesExactlyAsFarAsTheFog()
        {
            terrain.SetStreamTarget(playerGo.transform);
            var day = CreateDayCycle();
            yield return null;
            float fog = ToTheStars.Core.Game.FogModel.VisibleDistance(day.Settings);
            Assert.AreEqual(fog, terrain.ViewDistanceAhead, 1e-3f, "extra 0 = exactly as far as the fog lets you see");

            terrain.ExtraDistanceBeyondFog = 200f;
            Assert.AreEqual(fog + 200f, terrain.ViewDistanceAhead, 1e-3f, "the inspector value adds distance beyond the fog");
        }

        [UnityTest]
        public IEnumerator Sunrise_TurnsNightIntoDay()
        {
            var day = CreateDayCycle();
            day.TimeOverride = 0f;
            yield return null;
            float nightIntensity = sun.intensity;

            day.TimeOverride = 200f;
            yield return null;

            Assert.Greater(Vector3.Dot(sun.transform.forward, Vector3.down), 0.4f, "sun high in the sky");
            Assert.Greater(sun.intensity, nightIntensity);
            Assert.IsFalse(day.Stars.IsVisible, "stars gone by day");
        }

        [UnityTest]
        public IEnumerator Night_UsesRunTime_SoTheStartScreenStaysDark()
        {
            var day = CreateDayCycle();
            player.SetHeld(true);
            float heldAt = player.SimulationTime;
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(heldAt, player.SimulationTime, 1e-5f, "run time stands still on the start screen");
            Assert.IsTrue(day.Stars.IsVisible);
        }

        [UnityTest]
        public IEnumerator Sky_UsesTheCustomShader_AndMeltsIntoTheFog()
        {
            var day = CreateDayCycle();
            foreach (float t in new[] { 0f, 12f, 200f })
            {
                day.TimeOverride = t;
                yield return null;

                var sky = RenderSettings.skybox;
                Assert.IsNotNull(sky);
                Assert.AreEqual("ToTheStars/Sky", sky.shader.name);
                Assert.AreSame(day.Sky, sky);
                Color horizon = sky.GetColor("_HorizonColor");
                Assert.AreEqual(RenderSettings.fogColor.r, horizon.r, 1e-3f, $"t={t}: horizon = fog");
                Assert.AreEqual(RenderSettings.fogColor.g, horizon.g, 1e-3f);
                Assert.AreEqual(RenderSettings.fogColor.b, horizon.b, 1e-3f);
                Vector3 sunDir = sky.GetVector("_SunDirection");
                Assert.Greater(Vector3.Dot(sunDir.normalized, -sun.transform.forward), 0.999f, "sun disc where the light comes from");
            }
            Assert.Greater(day.Sky.GetColor("_SunColor").maxColorComponent, 1.5f, "HDR sun by day → bloom");
        }

        ShipEffects CreateEffects()
        {
            var visual = new GameObject("ShipVisual");
            visual.transform.SetParent(playerGo.transform, false);
            visual.AddComponent<ShipVisual>();
            var fx = playerGo.AddComponent<ShipEffects>();
            fx.BuildDefault(visual.transform, null, null);
            return fx;
        }

        [UnityTest]
        public IEnumerator Dust_FliesWhileRidingOnTheGround()
        {
            var fx = CreateEffects();
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsFalse(player.State.Airborne);
            Assert.Greater(fx.CurrentDustRate, 0f);
        }

        [UnityTest]
        public IEnumerator Dust_HasTheColourOfTheLitSand_DarkAtNight_BrightByDay()
        {
            var fx = CreateEffects();
            var day = CreateDayCycle();
            day.TimeOverride = 0f;
            for (int i = 0; i < 3; i++) yield return null;
            Color night = fx.CurrentDustColor;

            day.TimeOverride = 200f;
            for (int i = 0; i < 3; i++) yield return null;
            Color noon = fx.CurrentDustColor;

            float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            Assert.Greater(Lum(noon), Lum(night) * 1.8f, "dust follows the light — no beige glow at night");
            Assert.Greater(noon.r, noon.b, "sand hue by day");
            var main = fx.Dust.main;
            Assert.AreEqual(noon.r, main.startColor.colorMax.r, 1e-3f, "new particles get the lit sand colour");
        }

        [UnityTest]
        public IEnumerator Dust_Stops_OnTheStartScreen()
        {
            var fx = CreateEffects();
            player.SetHeld(true);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, fx.CurrentDustRate, 1e-5f);
        }

        [UnityTest]
        public IEnumerator Teleport_ClearsEngineTrails()
        {
            var fx = CreateEffects();
            Assert.AreEqual(2, fx.Trails.Length, "one trail per engine nozzle");
            for (int i = 0; i < 40; i++) yield return new WaitForFixedUpdate();
            yield return null;
            Assert.Greater(fx.Trails[0].positionCount, 0, "trail behind the moving ship");

            input.Dash = 1;
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.Less(fx.Trails[0].positionCount, 3, "no long line across the screen after the teleport");
        }
    }
}
