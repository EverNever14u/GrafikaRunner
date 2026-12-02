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
    public class ShipVisualTests
    {
        class FakeInput : IPlayerInputSource
        {
            public PlayerInput Value;
            public PlayerInput Read() => Value;
        }

        GameObject terrainGo, playerGo;
        TerrainGenerator terrain;
        PlayerController player;
        ShipVisual ship;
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
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(playerGo);
            Object.Destroy(terrainGo);
        }

        [UnityTest]
        public IEnumerator Launch_ModelKeepsItsAngle_ThenTurnsSmoothlyIntoTheFlight()
        {
            for (int i = 0; i < 10; i++) yield return null;
            Quaternion before = ship.transform.rotation;

            // finał: statek zamrożony, a cały obiekt gracza dostaje kąt lotu w jednej klatce (jak w FinaleDirector)
            player.Freeze();
            playerGo.transform.rotation = Quaternion.Euler(-39f, 0f, 0f);
            yield return null;
            Assert.Less(Quaternion.Angle(before, ship.transform.rotation), 4f, "no sudden jump of the model at take-off");

            yield return new WaitForSeconds(1.5f);
            Assert.Less(Quaternion.Angle(ship.transform.localRotation, Quaternion.identity), 2f,
                "after a moment the model points exactly along the flight");
        }

        [UnityTest]
        public IEnumerator ShipVisual_BuildsMeshWithOneSubmeshPerPart()
        {
            yield return null;

            var mesh = ship.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsNotNull(mesh);
            Assert.Greater(mesh.vertexCount, 0);
            Assert.AreEqual(4, mesh.subMeshCount);
            Assert.AreEqual(4, ship.GetComponent<MeshRenderer>().sharedMaterials.Length);
        }

        [UnityTest]
        public IEnumerator ShipVisual_KeepsMeshAssignedFromModel()
        {
            var modelGo = new GameObject("ModelShip");
            modelGo.transform.SetParent(playerGo.transform, false);
            var baked = new Mesh { name = "BakedShip", vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 } };
            modelGo.AddComponent<MeshFilter>().sharedMesh = baked;
            modelGo.AddComponent<ShipVisual>();
            yield return null;

            Assert.AreSame(baked, modelGo.GetComponent<MeshFilter>().sharedMesh, "a model's mesh must not be replaced");
            Object.Destroy(baked);
        }

        [UnityTest]
        public IEnumerator Ship_HoversAboveGround()
        {
            for (int i = 0; i < 10; i++) yield return null;

            Vector3 p = ship.transform.position;
            Assert.Greater(p.y, terrain.Field.Height(p.x, p.z) + 0.3f);
        }

        [UnityTest]
        public IEnumerator Ship_BanksIntoTurn_AndLevelsOutAfter()
        {
            input.Value = new PlayerInput(1f, false);
            for (int i = 0; i < 40; i++) yield return new WaitForFixedUpdate();
            yield return null;
            float bankedRoll = Mathf.DeltaAngle(0f, ship.transform.localEulerAngles.z);

            input.Value = new PlayerInput(0f, false);
            for (int i = 0; i < 150; i++) yield return new WaitForFixedUpdate();
            yield return null;
            float levelRoll = Mathf.DeltaAngle(0f, ship.transform.localEulerAngles.z);

            Assert.Less(bankedRoll, -5f, "right turn → right wing down");
            Assert.Less(Mathf.Abs(levelRoll), 3f);
        }
    }
}
