using System.Collections;
using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class PlayerControllerTests
    {
        class FakeInput : IPlayerInputSource
        {
            public PlayerInput Value;
            public PlayerInput Read() => Value;
        }

        GameObject terrainGo, playerGo;
        TerrainGenerator terrain;
        PlayerController player;
        FakeInput input;

        [SetUp]
        public void SetUp()
        {
            terrainGo = new GameObject("Terrain");
            terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(11);

            playerGo = new GameObject("Player");
            player = playerGo.AddComponent<PlayerController>();
            input = new FakeInput();
            player.SetInputSource(input);
            player.Initialize(terrain);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(playerGo);
            Object.Destroy(terrainGo);
        }

        static IEnumerator FixedSteps(int count)
        {
            for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator Player_StartsOnTerrainAtStartPosition()
        {
            yield return null;

            Assert.IsFalse(player.State.Airborne);
            Assert.AreEqual(terrain.Field.Height(player.State.X, player.State.Z), player.State.Y, 1e-3f);
            Assert.AreEqual(0f, player.State.X, 1e-3f);
        }

        [UnityTest]
        public IEnumerator Player_MovesForwardEveryFixedStep()
        {
            yield return null;
            for (int i = 0; i < 50; i++)
            {
                float z = player.State.Z;
                yield return new WaitForFixedUpdate();
                Assert.Greater(player.State.Z, z, $"fixed step {i}");
            }
        }

        [UnityTest]
        public IEnumerator Player_TransformFollowsSimulatedState()
        {
            yield return FixedSteps(20);
            yield return null;

            var p = playerGo.transform.position;
            Assert.AreEqual(player.State.Z, p.z, 1f);
            Assert.AreEqual(player.State.Y, p.y, 1f);
        }

        [UnityTest]
        public IEnumerator Player_HorizontalInput_MovesRight()
        {
            input.Value = new PlayerInput(1f, false);
            yield return FixedSteps(25);

            Assert.Greater(player.State.X, 0.5f);
        }

        [UnityTest]
        public IEnumerator Player_TerrainRegenerated_RestartsAtBeginning()
        {
            yield return FixedSteps(50);
            float travelled = player.State.Z;

            terrain.Generate(12);
            yield return null;

            Assert.Less(player.State.Z, travelled);
            Assert.AreEqual(terrain.Field.Height(player.State.X, player.State.Z), player.State.Y, 1e-3f);
        }
    }
}
