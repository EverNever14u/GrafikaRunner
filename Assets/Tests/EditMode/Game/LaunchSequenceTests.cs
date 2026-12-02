using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class LaunchSequenceTests
    {
        static readonly FinaleSettings S = new FinaleSettings
        {
            launchAcceleration = 40f, minLaunchPitch = 15f, maxPitch = 75f, skyDelay = 1f, skyDuration = 4f
        };

        static readonly Vector3 Start = new Vector3(2f, 60f, 5000f);

        // zjazd z rampy: 40 m/s w górę, 50 m/s do przodu, 3 m/s w bok
        static LaunchSequence Launch() => new LaunchSequence(Start, new Vector3(3f, 40f, 50f), S);

        static float LaunchAngle => Mathf.Atan2(40f, 50f) * Mathf.Rad2Deg; // ≈ 38.7°

        [Test]
        public void StartsWhereTheShipIs()
        {
            Assert.AreEqual(Start, Launch().PositionAt(0f));
        }

        [Test]
        public void FliesStraight_InTheDirectionItWasLaunched()
        {
            var l = Launch();
            Vector3 dir = new Vector3(0f, 40f, 50f).normalized;
            foreach (float t in new[] { 0.5f, 2f, 5f, 10f })
            {
                Vector3 travelled = l.PositionAt(t) - Start;
                Assert.Greater(Vector3.Dot(travelled.normalized, dir), 0.99999f, $"t={t}: no curve, a straight line");
            }
        }

        [Test]
        public void Pitch_StaysAtTheLaunchAngle()
        {
            var l = Launch();
            foreach (float t in new[] { 0f, 1f, 4f, 20f })
                Assert.AreEqual(LaunchAngle, l.PitchAt(t), 1e-3f, $"t={t}: the nose does not turn");
        }

        [Test]
        public void ShipSpeedsUp_AndDisappearsIntoTheSky()
        {
            var l = Launch();
            float d1 = (l.PositionAt(1f) - Start).magnitude, d2 = (l.PositionAt(2f) - Start).magnitude;
            Assert.Greater(d2 - d1, d1, "accelerates along the line");
            Assert.Greater(l.PositionAt(6f).y, Start.y + 500f, "far up after a few seconds");
        }

        [Test]
        public void SidewaysDrift_IsRemoved()
        {
            Assert.AreEqual(2f, Launch().PositionAt(5f).x, 1e-4f);
        }

        [Test]
        public void FlatTakeOff_StillClimbs_AtTheMinimumAngle()
        {
            var flat = new LaunchSequence(Start, new Vector3(0f, 0f, 60f), S);
            Assert.AreEqual(15f, flat.PitchAt(0f), 1e-3f);
            Assert.Greater(flat.PositionAt(3f).y, Start.y + 10f);
        }

        [Test]
        public void SteepTakeOff_IsLimited()
        {
            var steep = new LaunchSequence(Start, new Vector3(0f, 100f, 5f), S);
            Assert.AreEqual(75f, steep.PitchAt(0f), 1e-3f);
        }

        [Test]
        public void Sky_TurnsToSpace_AfterTheDelay()
        {
            var l = Launch();
            Assert.AreEqual(0f, l.SkyBlend(0.5f), 1e-5f);
            Assert.Greater(l.SkyBlend(3f), 0.2f);
            Assert.Less(l.SkyBlend(3f), 0.8f);
            Assert.AreEqual(1f, l.SkyBlend(5f), 1e-5f);
        }

        [Test]
        public void Stars_FadeIn_WithTheDarkSky()
        {
            var l = Launch();
            Assert.AreEqual(0f, l.StarsAlpha(1f), 1e-5f);
            Assert.LessOrEqual(l.StarsAlpha(2.5f), l.SkyBlend(2.5f), "stars appear once the sky is dark enough");
            Assert.AreEqual(1f, l.StarsAlpha(6f), 1e-5f);
        }

        // ---------- kamera w finale ----------

        [Test]
        public void Camera_FollowsTheShip_RightAfterTheLaunch()
        {
            Assert.IsFalse(S.ShouldReleaseCamera(0f, 0f));
            Assert.IsFalse(S.ShouldReleaseCamera(0.5f, 10f));
        }

        [Test]
        public void Camera_StopsFollowing_OnceTheShipIsHighAboveTheGround()
        {
            var s = new FinaleSettings { cameraFollowTime = 2f, cameraReleaseHeight = 40f };
            Assert.IsTrue(s.ShouldReleaseCamera(1f, 41f), "high enough");
            Assert.IsTrue(s.ShouldReleaseCamera(2.01f, 5f), "or after the follow time, whatever comes first");
            Assert.IsFalse(s.ShouldReleaseCamera(1f, 20f));
        }

        [Test]
        public void Credits_ComeAfterTheCameraLetsGo()
        {
            var s = new FinaleSettings();
            Assert.Greater(s.creditsDelay, s.cameraFollowTime, "credits roll once the camera stands still");
        }
    }
}
