using System.Collections;
using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.CameraRig;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class GameTuningIntegrationTests
    {
        class NoInput : IPlayerInputSource
        {
            public PlayerInput Read() => new PlayerInput(0f, false);
        }

        GameObject configGo, terrainGo, playerGo, cameraGo;
        GameConfig config;
        GameTuning tuning;

        [SetUp]
        public void SetUp()
        {
            tuning = ScriptableObject.CreateInstance<GameTuning>();
            configGo = new GameObject("GameConfig");
            config = configGo.AddComponent<GameConfig>();
            config.SetTuning(tuning);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in new[] { cameraGo, playerGo, terrainGo, configGo })
                if (go != null) Object.Destroy(go);
            Object.Destroy(tuning);
        }

        TerrainGenerator CreateTerrain()
        {
            terrainGo = new GameObject("Terrain");
            return terrainGo.AddComponent<TerrainGenerator>();
        }

        PlayerController CreatePlayer(TerrainGenerator terrain)
        {
            playerGo = new GameObject("Player");
            var player = playerGo.AddComponent<PlayerController>();
            player.SetInputSource(new NoInput());
            player.Initialize(terrain);
            return player;
        }

        [UnityTest]
        public IEnumerator Terrain_UsesTuningFromGameConfig()
        {
            tuning.Terrain.trackHalfWidth = 50f;

            var terrain = CreateTerrain();
            yield return null;

            Assert.AreSame(tuning.Terrain, terrain.FieldSettings);
            Assert.AreEqual(50f, terrain.Field.TrackHalfWidth, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Terrain_TuningChange_RegeneratesWithSameSeed()
        {
            var terrain = CreateTerrain();
            terrain.Generate(77);
            yield return null;
            int before = terrain.Field.Features.Count;

            tuning.Terrain.singlesPer10000m2 = 0f;
            tuning.Terrain.singleMinPer10000m2 = 0f;
            tuning.NotifyChanged();
            yield return null;

            Assert.AreEqual(77, terrain.Field.Seed);
            Assert.Less(terrain.Field.Features.Count, before);
        }

        [UnityTest]
        public IEnumerator Player_UsesTuningMotion()
        {
            tuning.Motion.startSpeed = 20f;
            var terrain = CreateTerrain();

            var player = CreatePlayer(terrain);

            // sprawdzamy od razu: strategia prędkości zaczyna przyspieszać już w pierwszym kroku fizyki
            Assert.AreEqual(20f, player.State.Speed, 0.5f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Player_MotionChange_AppliesLive_WithoutRestart()
        {
            var terrain = CreateTerrain();
            var player = CreatePlayer(terrain);
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            float travelled = player.State.Z;

            tuning.Motion.minForwardSpeed = 40f;
            tuning.NotifyChanged();
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();

            Assert.Greater(player.State.Z, travelled, "player keeps going, no restart");
            Assert.GreaterOrEqual(player.State.ForwardSpeed, 40f - 1e-3f, "new motion settings are used");
        }

        [UnityTest]
        public IEnumerator Camera_UsesTuningCamera()
        {
            tuning.Camera.baseFov = 70f;
            tuning.Camera.fovPerSpeed = 0f;
            var terrain = CreateTerrain();
            CreatePlayer(terrain);

            cameraGo = new GameObject("Camera");
            var cam = cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<CameraFollow>().SetTarget(playerGo.transform);
            yield return null;
            yield return null;

            Assert.AreEqual(70f, cam.fieldOfView, 1e-3f);
        }

        [UnityTest]
        public IEnumerator SwitchingActiveTuning_IsPickedUpByComponents()
        {
            var terrain = CreateTerrain();
            yield return null;

            var other = ScriptableObject.CreateInstance<GameTuning>();
            other.Terrain.trackHalfWidth = 80f;
            config.SetTuning(other);
            yield return null;

            Assert.AreSame(other.Terrain, terrain.FieldSettings);
            Assert.AreEqual(80f, terrain.Field.TrackHalfWidth, 1e-4f);
            Object.Destroy(other);
        }
    }
}
