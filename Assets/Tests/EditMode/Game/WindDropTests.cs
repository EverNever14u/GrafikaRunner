using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Wiatr tylko w oknie czasu przejazdu (2. drop w muzyce: 1:51–2:25) i gęstsza mgła w tym czasie.</summary>
    public class WindDropTests
    {
        const float Start = 111f, End = 145f, FadeIn = 2f, FadeOut = 3f;

        static float W(float t) => WindSand.Window(t, Start, End, FadeIn, FadeOut);

        [Test]
        public void Wind_IsOff_OutsideTheWindow()
        {
            Assert.AreEqual(0f, W(0f), "not in the menu / at the start");
            Assert.AreEqual(0f, W(110.9f), "not before 1:51");
            Assert.AreEqual(0f, W(145f), "gone at 2:25");
            Assert.AreEqual(0f, W(170f), "not after 2:25");
        }

        [Test]
        public void Wind_RisesAtTheStart_FullInTheMiddle_FadesBeforeTheEnd()
        {
            Assert.AreEqual(0.5f, W(Start + FadeIn * 0.5f), 1e-3f, "swells in at 1:51");
            Assert.AreEqual(1f, W(Start + FadeIn), 1e-5f);
            Assert.AreEqual(1f, W(128f), 1e-5f, "full strength in the middle");
            Assert.AreEqual(0.5f, W(End - FadeOut * 0.5f), 1e-3f, "dies down towards 2:25");
        }

        [Test]
        public void MenuWind_BlowsWhereTheShipPoints_Horizontally()
        {
            var nose = new UnityEngine.Vector3(0.3f, 0.2f, 0.9f);
            var dir = WindSand.MenuWindDirection(nose);
            Assert.AreEqual(0f, dir.y, 1e-5f, "along the sand");
            Assert.AreEqual(1f, dir.magnitude, 1e-4f);
            Assert.Greater(UnityEngine.Vector3.Dot(dir, new UnityEngine.Vector3(0.3f, 0f, 0.9f).normalized), 0.999f, "where the nose points");
            Assert.AreEqual(1f, WindSand.MenuWindDirection(UnityEngine.Vector3.up).z, 1e-5f, "straight up → along the track");
        }

        [Test]
        public void NoWindow_MeansAlwaysOn()
        {
            Assert.AreEqual(1f, WindSand.Window(0f, 0f, 0f, FadeIn, FadeOut), "end <= start → always (e.g. for testing the look)");
        }

        static DayCycleModel Day()
        {
            var s = new VisualSettings
            {
                sunHorizonTime = 52f, fogEnd = 420f, fogSunriseEnd = 180f, fogSunriseBuild = 10f, fogSunriseClear = 12f,
                windStart = Start, windEnd = End, fogWindEnd = 280f, fogWindBuild = 4f, fogWindClear = 6f
            };
            return new DayCycleModel(s);
        }

        [Test]
        public void Fog_ThickensDuringTheWind_LessThanAtSunrise_ThenBackToNormal()
        {
            var day = Day();
            Assert.AreEqual(420f, day.FogEnd(100f), 1e-3f, "normal before the wind");
            Assert.AreEqual(420f, day.FogEnd(Start), 1e-3f, "starts thickening with the wind");
            Assert.That(day.FogEnd(Start + 2f), Is.InRange(281f, 419f), "thickening");
            Assert.AreEqual(280f, day.FogEnd(128f), 1e-3f, "thicker during the wind");
            Assert.Greater(day.FogEnd(128f), day.FogEnd(52f), "but not as thick as at sunrise");
            Assert.AreEqual(280f, day.FogEnd(End), 1e-3f, "still thick when the wind stops");
            Assert.That(day.FogEnd(End + 3f), Is.InRange(281f, 419f), "clearing after the wind");
            Assert.AreEqual(420f, day.FogEnd(End + 6f), 1e-3f, "back to normal");
        }

        [Test]
        public void Fog_WindOff_WhenNotSet()
        {
            var s = new VisualSettings { sunHorizonTime = 52f, fogEnd = 420f, fogSunriseEnd = 180f, windStart = Start, windEnd = End, fogWindEnd = 0f };
            Assert.AreEqual(420f, new DayCycleModel(s).FogEnd(128f), 1e-3f);
        }
    }
}
