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
        public void Ambient_GoesFromNightToDay()
        {
            Assert.AreEqual(S.ambientNight, Day.Ambient(0f));
            Assert.AreEqual(S.ambientDay, Day.Ambient(100f));
        }

        // ---------- niebo (Etap 9c) ----------

        static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        [Test]
        public void Sky_GoesFromNightToDay()
        {
            Assert.AreEqual(S.skyZenithNight, Day.SkyZenith(0f));
            Assert.AreEqual(S.skyHorizonNight, Day.SkyHorizon(0f));
            Assert.AreEqual(S.skyZenithDay, Day.SkyZenith(100f));
            Assert.AreEqual(S.skyHorizonDay, Day.SkyHorizon(100f));
        }

        [Test]
        public void Sky_IsDarkAtNight_AndBrightByDay()
        {
            Assert.Less(Luminance(Day.SkyHorizon(0f)), 0.15f);
            Assert.Less(Luminance(Day.SkyZenith(0f)), 0.1f);
            Assert.Greater(Luminance(Day.SkyHorizon(100f)), 0.7f);
            Assert.Greater(Luminance(Day.SkyZenith(100f)), 0.35f);
        }

        [Test]
        public void DaySky_IsCool_NotYellow()
        {
            Color zenith = Day.SkyZenith(100f), horizon = Day.SkyHorizon(100f);
            Assert.Greater(zenith.b, zenith.r + 0.2f, "blue-turquoise zenith");
            Assert.GreaterOrEqual(horizon.b, horizon.r, "pale, cool horizon — contrasts with the warm sand");
            Assert.GreaterOrEqual(horizon.g, horizon.r);
        }

        [Test]
        public void SunriseSky_HasVioletZenith_AndWarmHorizon()
        {
            float sunrise = S.nightDuration + S.sunriseDuration * 0.3f;
            Color zenith = Day.SkyZenith(sunrise), horizon = Day.SkyHorizon(sunrise);
            Assert.Greater(zenith.b, zenith.r, "cool, violet zenith");
            Assert.Greater(horizon.r, horizon.b + 0.2f, "peach glow at the horizon");
            Assert.Greater(horizon.r, horizon.g, "peach/pink, not yellow");
        }

        [Test]
        public void SkyHorizon_IsBrighterThanZenith_ByDay()
        {
            Assert.Greater(Luminance(Day.SkyHorizon(100f)), Luminance(Day.SkyZenith(100f)));
        }

        [Test]
        public void FogColor_MatchesTheSkyHorizon_AtAnyTime()
        {
            for (float t = 0f; t <= 40f; t += 0.5f)
                Assert.AreEqual(Day.SkyHorizon(t), Day.FogColor(t), $"t={t}: fog must melt into the sky");
        }

        [Test]
        public void SunDisc_IsHdr_ForBloom()
        {
            Color day = Day.SunDiscColor(100f);
            Assert.Greater(day.maxColorComponent, 1.5f, "brighter than white → bloom");
            Color sunrise = Day.SunDiscColor(S.nightDuration + S.sunriseDuration * 0.3f);
            Assert.Greater(sunrise.r, sunrise.b, "warm disc at sunrise");
        }

        [Test]
        public void SunDisc_IsLarge_AndHaloIsWider()
        {
            var s = new VisualSettings();
            Assert.GreaterOrEqual(s.sunDiscSize, 2f, "big, dramatic sun [deg]");
            Assert.Greater(s.sunHaloSize, s.sunDiscSize * 3f);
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
