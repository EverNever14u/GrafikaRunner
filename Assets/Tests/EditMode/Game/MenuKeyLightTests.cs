using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Światło statku w menu: pełne na ekranie startowym, po starcie płynnie gaśnie w czasie przejazdu kamery.</summary>
    public class MenuKeyLightTests
    {
        [Test]
        public void FullInTheMenu()
        {
            Assert.AreEqual(3f, MenuKeyLight.Intensity(3f, inMenu: true, secondsSinceStart: 0f, fadeTime: 1.8f), 1e-5f);
            Assert.AreEqual(3f, MenuKeyLight.Intensity(3f, inMenu: true, secondsSinceStart: 99f, fadeTime: 1.8f), 1e-5f);
        }

        [Test]
        public void FadesOutSmoothly_AfterStart()
        {
            float prev = 3f;
            for (float t = 0.1f; t <= 1.8f; t += 0.1f)
            {
                float i = MenuKeyLight.Intensity(3f, inMenu: false, secondsSinceStart: t, fadeTime: 1.8f);
                Assert.LessOrEqual(i, prev + 1e-5f, "never brightens");
                prev = i;
            }
            Assert.AreEqual(3f, MenuKeyLight.Intensity(3f, false, 0f, 1.8f), 1e-4f, "starts from full — no pop");
            float mid = MenuKeyLight.Intensity(3f, false, 0.9f, 1.8f);
            Assert.That(mid, Is.InRange(0.5f, 2.5f));
        }

        [Test]
        public void OffDuringTheRun()
        {
            Assert.AreEqual(0f, MenuKeyLight.Intensity(3f, false, 1.8f, 1.8f), 1e-5f);
            Assert.AreEqual(0f, MenuKeyLight.Intensity(3f, false, 60f, 1.8f), 1e-5f);
            Assert.AreEqual(0f, MenuKeyLight.Intensity(3f, false, 0.5f, 0f), 1e-5f, "no fade time = off immediately");
        }
    }
}
