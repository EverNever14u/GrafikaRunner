using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class ScreenFadeModelTests
    {
        [Test]
        public void StartsAtTheGivenAlpha_NotFading()
        {
            var fade = new ScreenFadeModel(1f);
            Assert.AreEqual(1f, fade.Alpha);
            Assert.IsFalse(fade.IsFading);
        }

        [Test]
        public void FadesToTheTarget_InTheGivenTime()
        {
            var fade = new ScreenFadeModel(0f);
            fade.Begin(1f, 0.8f);
            Assert.IsTrue(fade.IsFading);

            fade.Tick(0.4f);
            Assert.AreEqual(0.5f, fade.Alpha, 1e-3f, "halfway in time = halfway in alpha (symmetric easing)");
            fade.Tick(0.4f);
            Assert.AreEqual(1f, fade.Alpha, 1e-5f);
            Assert.IsFalse(fade.IsFading);
        }

        [Test]
        public void EasesInAndOut_SlowAtBothEnds()
        {
            var fade = new ScreenFadeModel(0f);
            fade.Begin(1f, 1f);
            fade.Tick(0.1f);
            Assert.Less(fade.Alpha, 0.1f, "starts gently");
            fade.Tick(0.8f);
            Assert.Greater(fade.Alpha, 0.9f, "ends gently");
        }

        [Test]
        public void FadeIn_GoesFromBlackToClear()
        {
            var fade = new ScreenFadeModel(1f);
            fade.Begin(0f, 1.2f);
            fade.Tick(0.6f);
            Assert.AreEqual(0.5f, fade.Alpha, 1e-3f);
            fade.Tick(1f);
            Assert.AreEqual(0f, fade.Alpha, 1e-5f);
        }

        [Test]
        public void ZeroDuration_JumpsToTheTarget()
        {
            var fade = new ScreenFadeModel(0f);
            fade.Begin(1f, 0f);
            Assert.AreEqual(1f, fade.Alpha);
            Assert.IsFalse(fade.IsFading);
        }

        [Test]
        public void Begin_ContinuesFromTheCurrentAlpha()
        {
            var fade = new ScreenFadeModel(0f);
            fade.Begin(1f, 1f);
            fade.Tick(0.5f);
            fade.Begin(0f, 1f);
            Assert.AreEqual(0.5f, fade.Alpha, 1e-3f, "no jump when a fade is interrupted");
        }
    }
}
