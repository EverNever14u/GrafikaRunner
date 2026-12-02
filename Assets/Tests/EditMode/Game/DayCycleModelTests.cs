using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class DayCycleModelTests
    {
        static readonly VisualSettings S = new VisualSettings
        {
            nightDuration = 6f, sunriseDuration = 14f, sunPitchNight = -12f, sunPitchDay = 38f,
            sunIntensityNight = 0.15f, sunIntensityDay = 1.2f
        };

        static readonly DayCycleModel Day = new DayCycleModel(S);

        [Test]
        public void StartsAtNight_SunBelowHorizon_StarsVisible()
        {
            Assert.AreEqual(0f, Day.Phase(0f), 1e-5f);
            Assert.AreEqual(-12f, Day.SunPitch(0f), 1e-4f);
            Assert.AreEqual(1f, Day.StarsAlpha(0f), 1e-5f);
            Assert.AreEqual(0.15f, Day.SunIntensity(0f), 1e-4f);
        }

        [Test]
        public void NightLasts_UntilTheSunriseBegins()
        {
            Assert.AreEqual(0f, Day.Phase(5.9f), 1e-5f);
            Assert.Greater(Day.Phase(7f), 0f);
        }

        [Test]
        public void SunRises_SmoothlyAndMonotonically()
        {
            float previous = Day.SunPitch(6f);
            for (float t = 6.5f; t <= 20f; t += 0.5f)
            {
                float pitch = Day.SunPitch(t);
                Assert.GreaterOrEqual(pitch, previous - 1e-4f, $"t={t}");
                previous = pitch;
            }
            Assert.AreEqual(38f, Day.SunPitch(20f), 1e-4f, "full day after the sunrise");
            Assert.AreEqual(38f, Day.SunPitch(300f), 1e-4f);
        }

        [Test]
        public void Stars_FadeOut_DuringTheFirstHalfOfTheSunrise()
        {
            Assert.AreEqual(0f, Day.StarsAlpha(6f + 7f + 0.01f), 1e-3f);
            Assert.Less(Day.StarsAlpha(9f), 1f);
        }

        [Test]
        public void SunColor_IsWarmAtSunrise_AndNeutralByDay()
        {
            Color sunrise = Day.SunColor(6f + 14f * 0.3f);
            Assert.Greater(sunrise.r, sunrise.b + 0.3f, "orange at sunrise");
            Color day = Day.SunColor(100f);
            Assert.AreEqual(S.sunColorDay, day);
            Color night = Day.SunColor(0f);
            Assert.Greater(night.b, night.r, "cold blue light at night");
        }

        [Test]
        public void Ambient_And_Fog_GoFromNightToDay()
        {
            Assert.AreEqual(S.ambientNight, Day.Ambient(0f));
            Assert.AreEqual(S.ambientDay, Day.Ambient(100f));
            Assert.AreEqual(S.fogNight, Day.FogColor(0f));
            Assert.AreEqual(S.fogDay, Day.FogColor(100f));
        }

        [Test]
        public void Moon_LightsTheNight_AndFadesAtSunrise()
        {
            var s = new VisualSettings { nightDuration = 6f, sunriseDuration = 14f, moonIntensity = 0.5f };
            var d = new DayCycleModel(s);
            Assert.AreEqual(0.5f, d.MoonIntensity(0f), 1e-5f);
            Assert.AreEqual(0f, d.MoonIntensity(100f), 1e-5f);
            Assert.Greater(Vector3.Dot(d.MoonRotation * Vector3.forward, Vector3.down), 0.3f, "moon shines from above");
        }

        [Test]
        public void ZeroSunrise_SwitchesInstantly()
        {
            var instant = new DayCycleModel(new VisualSettings { nightDuration = 2f, sunriseDuration = 0f });
            Assert.AreEqual(0f, instant.Phase(1.9f), 1e-5f);
            Assert.AreEqual(1f, instant.Phase(2f), 1e-5f);
        }
    }
}
