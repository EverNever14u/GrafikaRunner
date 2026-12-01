using System.Collections;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.Obstacles;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class ObstacleTests
    {
        class FakeInput : IPlayerInputSource
        {
            public PlayerInput Read() => new PlayerInput(0f);
        }

        GameObject terrainGo, obstaclesGo, playerGo;
        TerrainGenerator terrain;
        ObstacleSpawner spawner;

        [SetUp]
        public void SetUp()
        {
            terrainGo = new GameObject("Terrain");
            terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(6);

            obstaclesGo = new GameObject("Obstacles");
            spawner = obstaclesGo.AddComponent<ObstacleSpawner>();
            spawner.Initialize(terrain);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in new[] { playerGo, obstaclesGo, terrainGo })
                if (go != null) Object.Destroy(go);
        }

        PlayerController CreatePlayer()
        {
            playerGo = new GameObject("Player");
            var player = playerGo.AddComponent<PlayerController>();
            player.SetInputSource(new FakeInput());
            player.SetObstacles(spawner);
            player.Initialize(terrain);
            return player;
        }

        [UnityTest]
        public IEnumerator Spawner_CreatesOneObjectPerRock_StandingOnTerrain()
        {
            yield return null;

            Assert.Greater(spawner.Field.Count, 0);
            Assert.AreEqual(spawner.Field.Count, spawner.SpawnedCount);
            foreach (Transform rock in spawner.RocksRoot)
            {
                Vector3 p = rock.position;
                Assert.AreEqual(terrain.Field.Height(p.x, p.z), p.y, 1e-3f, rock.name);
            }
        }

        [UnityTest]
        public IEnumerator Player_HittingRock_Crashes_AndStops()
        {
            spawner.UseRocks(new[] { new RockSpec(0f, 30f, terrain.Field.Height(0f, 30f), 2f, 3f, 0, 0f) });
            var player = CreatePlayer();
            bool crashedEvent = false;
            player.Crashed += _ => crashedEvent = true;

            for (int i = 0; i < 300 && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();
            float zAtCrash = player.State.Z;
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.IsCrashed);
            Assert.IsTrue(crashedEvent);
            Assert.Less(zAtCrash, 30f, "crash happens at the rock, not after it");
            Assert.AreEqual(zAtCrash, player.State.Z, 1e-4f, "crashed ship stops");
        }

        [UnityTest]
        public IEnumerator Player_PassingBesideRock_DoesNotCrash()
        {
            spawner.UseRocks(new[] { new RockSpec(12f, 30f, terrain.Field.Height(12f, 30f), 2f, 3f, 0, 0f) });
            var player = CreatePlayer();

            while (player.State.Z < 40f) yield return new WaitForFixedUpdate();

            Assert.IsFalse(player.IsCrashed);
        }

        [UnityTest]
        public IEnumerator Streaming_OnlyRocksNearTarget_AreRendered_AndObjectsAreReused()
        {
            var target = new GameObject("StreamTarget");
            // osobny spawner z celem ustawionym od początku (ten z SetUp utworzył już obiekty dla wszystkich skał)
            var streamedGo = new GameObject("StreamedObstacles");
            try
            {
                var streamed = streamedGo.AddComponent<ObstacleSpawner>();
                streamed.SetStreamTarget(target.transform);
                streamed.Initialize(terrain);
                yield return null;

                Assert.Greater(streamed.Field.Count, streamed.SpawnedCount, "far rocks must not exist as objects");
                foreach (Transform rock in streamed.RocksRoot)
                    Assert.LessOrEqual(rock.position.z, streamed.ViewDistanceAhead + 1f, rock.name);

                for (float z = 0f; z < terrain.Field.TrackEnd; z += 100f)
                {
                    target.transform.position = new Vector3(0f, 0f, z);
                    yield return null;
                }

                foreach (Transform rock in streamed.RocksRoot)
                {
                    float dz = rock.position.z - target.transform.position.z;
                    Assert.That(dz, Is.InRange(-streamed.KeepBehind - 5f, streamed.ViewDistanceAhead + 5f), "passed rocks are removed");
                }
                Assert.Less(streamed.CreatedObjectCount, streamed.Field.Count / 2, "rock objects are pooled, not created for every rock");
            }
            finally
            {
                Object.Destroy(streamedGo);
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator Streaming_DoesNotAffectCollisions()
        {
            var target = new GameObject("StreamTarget");
            try
            {
                spawner.SetStreamTarget(target.transform); // obiekty skał tylko przy z = 0…
                var far = new RockSpec(0f, 30f, terrain.Field.Height(0f, 30f), 2f, 3f, 0, 0f);
                spawner.UseRocks(new[] { far });
                target.transform.position = new Vector3(0f, 0f, 3000f); // …a teraz daleko od skały
                var player = CreatePlayer();

                for (int i = 0; i < 300 && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();

                Assert.IsTrue(player.IsCrashed, "collisions use rock data, not rendered objects");
            }
            finally
            {
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator TerrainRegenerated_RespawnsRocks()
        {
            yield return null;
            var before = spawner.Field;

            terrain.Generate(7);
            yield return null;

            Assert.AreNotSame(before, spawner.Field);
            Assert.AreEqual(spawner.Field.Count, spawner.SpawnedCount);
        }
    }
}
