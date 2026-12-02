using NUnit.Framework;
using ToTheStars.Core.CameraRig;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.CameraRig
{
    public class MenuCameraShotTests
    {
        static readonly CameraRigSettings S = new CameraRigSettings
        {
            menuSide = 5.5f, menuForward = 3f, menuHeightAboveGround = 0.35f, menuLookHeight = 0.6f, menuLookAhead = 0f,
            menuTransitionTime = 1.8f
        };

        static readonly Vector3 Ship = new Vector3(0f, 1.2f, 10f);
        const float Ground = 0f;

        [Test]
        public void Camera_IsBesideTheShip_AndLowerThanIt()
        {
            Vector3 cam = MenuCameraShot.Position(Ship, Ground, S);
            Assert.AreEqual(5.5f, Mathf.Abs(cam.x - Ship.x), 1e-4f, "from the side");
            Assert.Less(cam.y, Ship.y, "from below");
            Assert.Greater(cam.z, Ship.z, "slightly in front — we see the nose");
        }

        [Test]
        public void Camera_LooksUpAtTheShip()
        {
            Vector3 cam = MenuCameraShot.Position(Ship, Ground, S);
            Vector3 look = MenuCameraShot.LookPoint(Ship, S) - cam;
            Assert.Greater(look.y, 0f, "looking up");
            Vector3 toShip = (Ship - cam).normalized;
            Assert.Greater(Vector3.Dot(look.normalized, toShip), 0.95f, "the ship is in the middle of the shot");
        }

        [Test]
        public void Ship_SitsLeftOfCentre_NoseTowardsTheMenuButtons()
        {
            // menu jest po prawej — statek po lewej stronie kadru, dziobem (oś +Z = prawo ekranu) w stronę przycisków
            var s = new CameraRigSettings { menuSide = 8f, menuForward = 3f, menuHeightAboveGround = 0.2f, menuLookHeight = 0.9f, menuLookAhead = 3f };
            Vector3 cam = MenuCameraShot.Position(Ship, Ground, s);
            var rot = Quaternion.LookRotation(MenuCameraShot.LookPoint(Ship, s) - cam, Vector3.up);
            Vector3 shipInView = Quaternion.Inverse(rot) * (Ship - cam);
            Assert.Less(shipInView.x, 0f, "ship on the left half of the screen");
            Vector3 noseRight = Quaternion.Inverse(rot) * Vector3.forward;
            Assert.Greater(noseRight.x, 0f, "the nose points to the right — towards the buttons");
        }

        [Test]
        public void Camera_NeverGoesBelowTheGround()
        {
            Vector3 cam = MenuCameraShot.Position(new Vector3(0f, 0.1f, 0f), groundHeight: 3f, S);
            Assert.GreaterOrEqual(cam.y, 3f + 0.35f - 1e-4f);
        }

        [Test]
        public void Transition_IsSmooth_FromTheMenuShot_ToTheChaseCamera()
        {
            Assert.AreEqual(0f, MenuCameraShot.Blend(0f, S), 1e-5f);
            Assert.AreEqual(1f, MenuCameraShot.Blend(1.8f, S), 1e-5f);
            Assert.AreEqual(1f, MenuCameraShot.Blend(5f, S), 1e-5f);
            float previous = 0f;
            for (float t = 0.1f; t <= 1.8f; t += 0.1f)
            {
                float b = MenuCameraShot.Blend(t, S);
                Assert.GreaterOrEqual(b, previous);
                previous = b;
            }
            Assert.Less(MenuCameraShot.Blend(0.1f, S), 0.05f, "eases in — no jerk when the run starts");
        }

        [Test]
        public void ZeroTransition_SwitchesAtOnce()
        {
            var s = new CameraRigSettings { menuTransitionTime = 0f };
            Assert.AreEqual(1f, MenuCameraShot.Blend(0f, s), 1e-5f);
        }
    }
}
