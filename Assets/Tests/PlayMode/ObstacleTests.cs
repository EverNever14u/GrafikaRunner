using System.Collections;
using System.Linq;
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
        public IEnumerator Spawner_CreatesDronesAndCrawlers_FromSections()
        {
            yield return null;

            Assert.Greater(spawner.Layout.Drones.Count, 0);
            Assert.Greater(spawner.Layout.Crawlers.Count, 0);
            Assert.AreEqual(spawner.Layout.Drones.Count, spawner.DronesRoot.GetComponentsInChildren<MeshFilter>()
                .Count(f => f.name.StartsWith("Drone_")));
            Assert.AreEqual(spawner.Layout.Crawlers.Count, spawner.CrawlersRoot.childCount);
        }

        [UnityTest]
        public IEnumerator Models_AreBiggerThanTheirColliders()
        {
            float ground = terrain.Field.Height(0f, 100f);
            var rock = new RockSpec(-20f, 100f, terrain.Field.Height(-20f, 100f), 4f, 3f, 0, 0f, 2f);
            var drone = new DroneSpec(100f, 0f, ground + 8f, 0f, 0f, 3f, 0f, 1.6f);
            var crawler = new CrawlerSpec(100f, 20f, 0f, 3f, 0f, 2f, 1.8f, terrain.Field.Height(20f, 100f));
            spawner.UseLayout(new[] { rock }, new[] { drone }, new[] { crawler });
            yield return null;

            var rockRenderer = spawner.RocksRoot.GetChild(0).GetComponent<MeshRenderer>();
            var droneRenderer = spawner.DronesRoot.Cast<Transform>().First(t => t.name.StartsWith("Drone_")).GetComponent<MeshRenderer>();
            var crawlerRenderer = spawner.CrawlersRoot.GetChild(0).GetComponent<MeshRenderer>();

            Assert.Greater(rockRenderer.bounds.extents.x, rock.Radius, "rock model wider than its collider");
            // dron się obraca: renderer.bounds to pudełko opisane na obróconym pudełku siatki (przy 45° o 41% za duże) — wynik
            // zależał od chwilowego obrotu. Mierzymy prawdziwą bryłę: najwęższy zasięg wierzchołków w dowolnym kierunku poziomym.
            var droneMesh = droneRenderer.GetComponent<MeshFilter>().sharedMesh;
            float scale = droneRenderer.transform.lossyScale.x;
            var vertices = droneMesh.vertices;
            float narrowest = float.MaxValue;
            for (int deg = 0; deg < 360; deg += 5)
            {
                var dir = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));
                narrowest = Mathf.Min(narrowest, vertices.Max(v => Vector3.Dot(v, dir)) * scale);
            }
            Assert.Greater(narrowest, drone.Radius * 1.1f, $"drone model ({droneMesh.name}) covers its collider in every direction");
            Assert.Greater(crawlerRenderer.bounds.extents.x, crawler.Radius * 1.1f, "crawler model bigger than its collider");
            Assert.Greater(crawlerRenderer.bounds.max.y - crawler.BaseY, crawler.Height, "crawler model taller than its collider");
        }

        [UnityTest]
        public IEnumerator Crawler_ModelMoves_LeftRight()
        {
            var crawler = new CrawlerSpec(60f, 0f, 10f, 2f, 0f, 1.6f, 1.5f, terrain.Field.Height(0f, 60f));
            spawner.UseLayout(new RockSpec[0], new DroneSpec[0], new[] { crawler });
            var go = spawner.CrawlersRoot.GetChild(0);

            float minX = float.MaxValue, maxX = float.MinValue;
            float start = Time.time;
            while (Time.time - start < 2.2f) // ponad jeden okres patrolu (2 s), niezależnie od FPS
            {
                yield return null;
                minX = Mathf.Min(minX, go.position.x);
                maxX = Mathf.Max(maxX, go.position.x);
            }

            Assert.Greater(maxX - minX, 8f, "crawler patrols across the track");
        }

        [UnityTest]
        public IEnumerator DroneShadow_LiesOnTerrain_UnderTheDrone()
        {
            float ground = terrain.Field.Height(0f, 80f);
            var drone = new DroneSpec(80f, 0f, ground + 5f, 3f, 0.4f, 3f, 0f, 0.9f);
            spawner.UseLayout(new RockSpec[0], new[] { drone }, new CrawlerSpec[0]);

            for (int i = 0; i < 20; i++)
            {
                yield return null;
                var droneGo = spawner.DronesRoot.Cast<Transform>().First(t => t.name.StartsWith("Drone_"));
                var shadow = spawner.DronesRoot.Cast<Transform>().First(t => t.name.StartsWith("DroneShadow_"));
                Assert.AreEqual(droneGo.position.x, shadow.position.x, 1e-3f, "shadow follows the drone");
                Assert.AreEqual(terrain.Surface.Height(shadow.position.x, shadow.position.z), shadow.position.y, 0.1f, "shadow on the sand");
                Assert.Greater(droneGo.position.y, shadow.position.y + 3f);
            }
        }

        [UnityTest]
        public IEnumerator Player_FlyingIntoDrone_Crashes()
        {
            // dron na wysokości statku jadącego po ziemi tylko w teście — sprawdzamy wykrywanie trafienia w przeszkodę latającą
            float ground = terrain.Field.Height(0f, 30f);
            var drone = new DroneSpec(30f, 0f, ground + 0.9f, 0f, 0f, 3f, 0f, 1f);
            spawner.UseLayout(new RockSpec[0], new[] { drone }, new CrawlerSpec[0]);
            var player = CreatePlayer();

            for (int i = 0; i < 300 && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.IsCrashed);
        }

        /// <summary>Wejście: jeden teleport w prawo, gdy statek minie zadane z.</summary>
        class TeleportAtZ : IPlayerInputSource
        {
            readonly PlayerController player;
            readonly float z;
            bool done;
            public TeleportAtZ(PlayerController player, float z) { this.player = player; this.z = z; }
            public PlayerInput Read()
            {
                if (done || player.State.Z < z) return new PlayerInput(0f);
                done = true;
                return new PlayerInput(0f, false, dash: 1);
            }
        }

        PlayerController CreateTeleportingPlayer(float teleportAtZ)
        {
            var player = CreatePlayer();
            player.SetInputSource(new TeleportAtZ(player, teleportAtZ));
            return player;
        }

        [UnityTest]
        public IEnumerator Teleport_PassesThroughRockInBetween()
        {
            // długa, wąska skała po prawej (x ≈ 3.3, z 22–38) — dokładnie między statkiem a celem teleportu
            float ground = terrain.Field.Height(3.3f, 30f);
            spawner.UseRocks(new[] { new RockSpec(3.3f, 30f, ground, 1f, 4f, 0, 0f, radiusZ: 8f) });
            var player = CreateTeleportingPlayer(28f);

            for (int i = 0; i < 300 && player.State.Z < 60f && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();

            Assert.IsFalse(player.IsCrashed, "teleport jumps over the obstacle in between");
            Assert.Greater(player.State.X, 5f, "ship is on the other side of the rock");
        }

        [UnityTest]
        public IEnumerator Teleport_IntoRock_Crashes()
        {
            var settings = new MotionSettings();
            float x = settings.dashDistance;
            spawner.UseRocks(new[] { new RockSpec(x, 31f, terrain.Field.Height(x, 31f), 2f, 4f, 0, 0f) });
            var player = CreateTeleportingPlayer(28f);

            for (int i = 0; i < 300 && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.IsCrashed);
            Assert.Less(player.State.Z, 31f);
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
