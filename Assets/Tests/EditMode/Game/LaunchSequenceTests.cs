using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class LaunchSequenceTests
    {
        static readonly FinaleSettings S = new FinaleSettings
        {
            launchAccelerationUp = 30f, launchAccelerationForward = 10f, maxPitch = 75f, skyDelay = 1f, skyDuration = 4f
        };

        static LaunchSequence Launch() => new LaunchSequence(new Vector3(2f, 60f, 5000f), new Vector3(3f, 40f, 50f), S);

        [Test]
        public void StartsWhereTheShipIs()
        {
            Assert.AreEqual(new Vector3(2f, 60f, 5000f), Launch().PositionAt(0f));
        }

        [Test]
        public void ShipRisesFaster_AndFaster_IntoTheSky()
        {
            var l = Launch();
            float y1 = l.PositionAt(1f).y, y2 = l.PositionAt(2f).y, y3 = l.PositionAt(3f).y;
            Assert.Greater(y2 - y1, y1 - 60f);
            Assert.Greater(y3 - y2, y2 - y1);
            Assert.Greater(l.PositionAt(6f).y, 60f + 500f, "far up after a few seconds - it disappears in the stars");
            Assert.Greater(l.PositionAt(3f).z, 5000f, "keeps going forward");
        }

        [Test]
        public void SidewaysDrift_IsRemoved()
        {
            Assert.AreEqual(2f, Launch().PositionAt(5f).x, 1e-4f);
        }

        [Test]
        public void Pitch_TurnsTheNoseUp_ButNotPastTheLimit()
        {
            var l = Launch();
            Assert.Greater(l.PitchAt(0f), 30f, "already climbing off the ramp");
            Assert.Greater(l.PitchAt(3f), l.PitchAt(0f));
            Assert.LessOrEqual(l.PitchAt(30f), 75f + 1e-3f);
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
    }
}
