using System.Collections;
using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Ship;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class DashHologramTests
    {
        class FakeInput : IPlayerInputSource
        {
            public PlayerInput Value;
            public bool Preview;
            public PlayerInput Read() => Value;
            public bool DashPreviewHeld => Preview;
        }

        GameObject terrainGo, playerGo;
        TerrainGenerator terrain;
        PlayerController player;
        ShipVisual ship;
        DashHologram hologram;
        FakeInput input;

        [SetUp]
        public void SetUp()
        {
            terrainGo = new GameObject("Terrain");
            terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(4);

            playerGo = new GameObject("PlayerShip");
            player = playerGo.AddComponent<PlayerController>();
            input = new FakeInput();
            player.SetInputSource(input);
            player.Initialize(terrain);

            var visualGo = new GameObject("ShipVisual");
            visualGo.transform.SetParent(playerGo.transform, false);
            ship = visualGo.AddComponent<ShipVisual>();

            hologram = playerGo.AddComponent<DashHologram>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(playerGo);
            Object.Destroy(terrainGo);
        }

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Holograms_AreHidden_WithoutShift()
        {
            yield return Frames(10);
            Assert.IsFalse(hologram.IsVisible);
            Assert.IsFalse(hologram.Left.GetComponent<MeshRenderer>().enabled);
            Assert.IsFalse(hologram.Right.GetComponent<MeshRenderer>().enabled);
        }

        [UnityTest]
        public IEnumerator Holograms_AppearWithShift_WhereTheDashEnds()
        {
            yield return Frames(5);
            input.Preview = true;
            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(hologram.IsVisible);
            Assert.IsTrue(hologram.Right.GetComponent<MeshRenderer>().enabled);

            var right = player.PredictDash(1).End;
            var left = player.PredictDash(-1).End;
            Vector3 shipPos = ship.transform.position;
            Assert.AreEqual(shipPos.x + (right.X - player.State.X), hologram.Right.position.x, 0.6f);
            Assert.AreEqual(shipPos.x + (left.X - player.State.X), hologram.Left.position.x, 0.6f);
            Assert.Greater(hologram.Right.position.x, shipPos.x + 3f, "right hologram clearly to the right");
            Assert.Less(hologram.Left.position.x, shipPos.x - 3f, "left hologram clearly to the left");
            Assert.AreEqual(shipPos.z, hologram.Right.position.z, 0.05f, "teleport is instant — right beside the ship");
            Assert.IsFalse(hologram.RightIsRed, "dash ready, nothing in the way");
        }

        [UnityTest]
        public IEnumerator Holograms_UseTheShipModel()
        {
            input.Preview = true;
            yield return Frames(5);
            Assert.AreSame(ship.GetComponent<MeshFilter>().sharedMesh, hologram.Right.GetComponent<MeshFilter>().sharedMesh);
        }

        [UnityTest]
        public IEnumerator Holograms_TurnRed_WhileDashIsUsed()
        {
            input.Preview = true;
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(hologram.DashReady);
            Assert.IsFalse(hologram.LeftIsRed || hologram.RightIsRed);
            float readyAlpha = hologram.CurrentAlpha;

            input.Value = new PlayerInput(0f, false, dash: 1);
            yield return new WaitForFixedUpdate();
            input.Value = new PlayerInput(0f);
            yield return new WaitForSeconds(0.3f);

            Assert.IsFalse(hologram.DashReady);
            Assert.IsTrue(hologram.LeftIsRed && hologram.RightIsRed, "used dash → red holograms");
            Assert.AreEqual(readyAlpha, hologram.CurrentAlpha, 1e-3f, "still clearly visible");
        }

        [UnityTest]
        public IEnumerator Holograms_FadeOut_AfterReleasingShift()
        {
            input.Preview = true;
            yield return new WaitForSeconds(0.3f);
            input.Preview = false;
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(hologram.IsVisible);
        }
    }
}
