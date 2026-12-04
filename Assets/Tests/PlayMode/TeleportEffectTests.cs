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
    public class TeleportEffectTests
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
        TeleportEffect effect;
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

            effect = playerGo.AddComponent<TeleportEffect>();
            effect.BuildDefault(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(playerGo);
            Object.Destroy(terrainGo);
        }

        IEnumerator Teleport(int direction)
        {
            input.Value = new PlayerInput(0f, false, dash: direction);
            yield return new WaitForFixedUpdate();
            input.Value = new PlayerInput(0f);
        }

        [UnityTest]
        public IEnumerator Teleport_RaisesTeleported_Once_FromWhereTheShipWas()
        {
            yield return new WaitForSeconds(0.2f);
            int calls = 0;
            PlayerState from = default, to = default;
            player.Teleported += (a, b) => { calls++; from = a; to = b; };
            float xBefore = player.State.X;

            yield return Teleport(1);
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, calls);
            Assert.AreEqual(xBefore, from.X, 0.01f);
            Assert.Greater(to.X - from.X, 3f, "a sideways jump to the right");
        }

        [UnityTest]
        public IEnumerator Teleport_LeavesAFadingAfterimage_WhereTheShipWas()
        {
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(effect.AfterimageVisible, "nothing before the teleport");
            float departureX = ship.transform.position.x;

            yield return Teleport(1);
            yield return null;

            Assert.IsTrue(effect.AfterimageVisible);
            Assert.AreEqual(departureX, effect.Afterimage.position.x, 0.6f, "left behind at the departure");
            Assert.AreSame(ship.GetComponent<MeshFilter>().sharedMesh, effect.Afterimage.GetComponent<MeshFilter>().sharedMesh,
                "the ship's own model");
            float alpha = effect.AfterimageAlpha;
            Assert.Greater(alpha, 0f);

            yield return new WaitForSeconds(0.1f);
            Assert.Less(effect.AfterimageAlpha, alpha, "fades");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(effect.AfterimageVisible, "gone soon after");
        }

        [UnityTest]
        public IEnumerator Teleport_EmitsSparks_AtBothEnds_AndAlongThePath()
        {
            yield return new WaitForSeconds(0.2f);
            float departureX = ship.transform.position.x;
            yield return Teleport(1);
            yield return null;
            float arrivalX = ship.transform.position.x;

            var ps = effect.Sparks;
            var particles = new ParticleSystem.Particle[ps.main.maxParticles];
            int n = ps.GetParticles(particles);
            Assert.Greater(n, 40, "a visible burst");

            int nearDeparture = 0, nearArrival = 0, between = 0;
            float lo = Mathf.Min(departureX, arrivalX) + 1.5f, hi = Mathf.Max(departureX, arrivalX) - 1.5f;
            for (int i = 0; i < n; i++)
            {
                float x = particles[i].position.x;
                if (Mathf.Abs(x - departureX) < 1.5f) nearDeparture++;
                if (Mathf.Abs(x - arrivalX) < 2.5f) nearArrival++;
                if (x > lo && x < hi) between++;
            }
            Assert.Greater(nearDeparture, 5, "sparks where the ship was");
            Assert.Greater(nearArrival, 5, "sparks where it appears");
            Assert.Greater(between, 3, "a streak along the jump");

            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, ps.particleCount, "short effect — all gone");
        }

        [UnityTest]
        public IEnumerator SparksOnly_BothEnds_NoStreak_NoAfterimage()
        {
            effect.ShowStreak = false;
            effect.ShowAfterimage = false;
            yield return new WaitForSeconds(0.2f);
            float departureX = ship.transform.position.x;
            yield return Teleport(1);
            yield return null;
            float arrivalX = ship.transform.position.x;

            Assert.IsFalse(effect.AfterimageVisible, "no ghost of the ship");
            var ps = effect.Sparks;
            var particles = new ParticleSystem.Particle[ps.main.maxParticles];
            int n = ps.GetParticles(particles);
            int nearDeparture = 0, nearArrival = 0, between = 0;
            float lo = Mathf.Min(departureX, arrivalX) + 2.5f, hi = Mathf.Max(departureX, arrivalX) - 2.5f;
            for (int i = 0; i < n; i++)
            {
                float x = particles[i].position.x;
                if (Mathf.Abs(x - departureX) < 1.5f) nearDeparture++;
                if (Mathf.Abs(x - arrivalX) < 2.5f) nearArrival++;
                if (x > lo && x < hi) between++;
            }
            Assert.Greater(nearDeparture, 5, "sparks where the ship was");
            Assert.Greater(nearArrival, 5, "sparks where it appears");
            Assert.AreEqual(0, between, "nothing along the jump");
        }

        [UnityTest]
        public IEnumerator Steering_WithoutTeleport_ShowsNoEffect()
        {
            input.Value = new PlayerInput(1f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, effect.Sparks.particleCount);
            Assert.IsFalse(effect.AfterimageVisible);
        }

        [UnityTest]
        public IEnumerator Holograms_AreFaint()
        {
            var hologram = playerGo.AddComponent<DashHologram>();
            input.Preview = true;
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(hologram.IsVisible);
            Assert.LessOrEqual(hologram.CurrentAlpha, 0.22f, "clear-path hologram is faint");
            Assert.LessOrEqual(hologram.BlockedAlpha, 0.28f, "red hologram is faint too");
        }
    }
}
