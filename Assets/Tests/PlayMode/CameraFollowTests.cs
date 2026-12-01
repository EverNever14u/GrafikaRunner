using System.Collections;
using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.CameraRig;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class CameraFollowTests
    {
        class FakeInput : IPlayerInputSource
        {
            public PlayerInput Value;
            public PlayerInput Read() => Value;
        }

        GameObject terrainGo, playerGo, cameraGo;

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(cameraGo);
            Object.Destroy(playerGo);
            Object.Destroy(terrainGo);
        }

        [UnityTest]
        public IEnumerator Camera_StaysBehindAndAbovePlayer_WhileSteering()
        {
            terrainGo = new GameObject("Terrain");
            var terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(8);

            playerGo = new GameObject("Player");
            var player = playerGo.AddComponent<PlayerController>();
            var input = new FakeInput { Value = new PlayerInput(1f, false) };
            player.SetInputSource(input);
            player.Initialize(terrain);

            cameraGo = new GameObject("Camera");
            cameraGo.AddComponent<Camera>();
            var follow = cameraGo.AddComponent<CameraFollow>();
            follow.SetTarget(playerGo.transform);

            for (int frame = 0; frame < 90; frame++)
            {
                if (frame == 45) input.Value = new PlayerInput(0f, false);
                yield return null;

                Vector3 cam = cameraGo.transform.position;
                Vector3 p = playerGo.transform.position;
                Assert.Less(cam.z, p.z, $"frame {frame}: camera must stay behind");
                Assert.Greater(cam.y, terrain.Surface.Height(cam.x, cam.z), $"frame {frame}: camera above ground");
                Assert.Greater(Vector3.Dot(cameraGo.transform.forward, (p - cam).normalized), 0.8f,
                    $"frame {frame}: player in front of camera");
            }
        }
    }
}
