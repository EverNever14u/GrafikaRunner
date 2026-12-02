using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class DustModelTests
    {
        static readonly Color Sand = new Color(0.81f, 0.55f, 0.26f);
        static readonly VisualSettings S = new VisualSettings();

        static Vector3 Shining(float pitchDeg) => Quaternion.Euler(pitchDeg, 180f, 0f) * Vector3.forward; // kierunek promieni

        static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        [Test]
        public void ByDay_DustIsBrightWarmSand()
        {
            var c = DustModel.LitColor(Sand, S.ambientDay, new[] { new DustModel.Light(S.sunColorDay, 1.2f, Shining(38f)) });
            Assert.Greater(Luminance(c), 0.45f);
            Assert.Greater(c.r, c.g);
            Assert.Greater(c.g, c.b, "sand hue");
        }

        [Test]
        public void AtNight_DustIsDark_NotGlowing()
        {
            var c = DustModel.LitColor(Sand, S.ambientNight, new[]
            {
                new DustModel.Light(S.moonColor, S.moonIntensity, Quaternion.Euler(S.moonPitch, S.moonYaw, 0f) * Vector3.forward),
                new DustModel.Light(S.sunColorNight, S.sunIntensityNight, Shining(-10f)),
            });
            Assert.Less(Luminance(c), 0.3f, "dust must not glow beige in the dark");
            Assert.Less(Luminance(c), Luminance(Sand) * 0.6f);
        }

        [Test]
        public void AtSunrise_DustIsWarm()
        {
            var c = DustModel.LitColor(Sand, Color.Lerp(S.ambientNight, S.ambientDay, 0.3f),
                new[] { new DustModel.Light(S.sunColorSunrise, 0.7f, Shining(6f)) });
            Assert.Greater(c.r, c.b + 0.15f);
        }

        [Test]
        public void LightBelowTheHorizon_AddsNothing()
        {
            var ambientOnly = DustModel.LitColor(Sand, S.ambientDay, new DustModel.Light[0]);
            var withLow = DustModel.LitColor(Sand, S.ambientDay, new[] { new DustModel.Light(Color.white, 3f, Shining(-15f)) });
            Assert.AreEqual(ambientOnly.r, withLow.r, 1e-5f);
            Assert.AreEqual(ambientOnly.b, withLow.b, 1e-5f);
        }

        [Test]
        public void HigherSun_LightsTheSandMore()
        {
            var low = DustModel.LitColor(Sand, S.ambientNight, new[] { new DustModel.Light(Color.white, 1f, Shining(8f)) });
            var high = DustModel.LitColor(Sand, S.ambientNight, new[] { new DustModel.Light(Color.white, 1f, Shining(60f)) });
            Assert.Greater(Luminance(high), Luminance(low));
        }

        [Test]
        public void Result_IsAValidColour_EvenWithVeryStrongLight()
        {
            var c = DustModel.LitColor(Sand, Color.white, new[] { new DustModel.Light(Color.white, 20f, Shining(90f)) });
            Assert.That(c.r, Is.InRange(0f, 1f));
            Assert.That(c.g, Is.InRange(0f, 1f));
            Assert.That(c.b, Is.InRange(0f, 1f));
        }
    }
}
