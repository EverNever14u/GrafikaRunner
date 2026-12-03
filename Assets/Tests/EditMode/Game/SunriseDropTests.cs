using NUnit.Framework;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Config;
using UnityEditor;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>
    /// Wschód pod muzykę (Etap 11): słońce staje na horyzoncie w momencie dropu utworu (48 s jazdy), mgła ogólnie rzadsza,
    /// ale gęstnieje przed wschodem i rozwiewa się, gdy słońce wychodzi.
    /// </summary>
    public class SunriseDropTests
    {
        static VisualSettings Drop() => new VisualSettings
        {
            sunHorizonTime = 48f, sunriseDuration = 100f, sunPitchNight = -10f, sunPitchDay = 38f,
            fogStart = 0f, fogEnd = 420f, fogSunriseEnd = 180f, fogSunriseBuild = 10f, fogSunriseClear = 12f
        };

        [Test]
        public void Sun_ReachesTheHorizon_ExactlyAtTheDrop()
        {
            var day = new DayCycleModel(Drop());
            Assert.AreEqual(0f, day.SunPitch(48f), 0.05f, "sun centre on the horizon at 48 s");
            Assert.Less(day.SunPitch(44f), -1f, "still below a few seconds before");
            Assert.Greater(day.SunPitch(52f), 1f, "up a few seconds after");
            Assert.AreEqual(48f, day.SunHorizonTime, 1e-3f);
        }

        [Test]
        public void DropTime_FollowsTheSunriseLength()
        {
            // ten sam moment na horyzoncie przy innej długości wschodu
            var s = Drop();
            s.sunriseDuration = 40f;
            Assert.AreEqual(0f, new DayCycleModel(s).SunPitch(48f), 0.05f);
        }

        [Test]
        public void WithoutDropTime_NightDurationStillRules()
        {
            var s = new VisualSettings { sunHorizonTime = 0f, nightDuration = 6f, sunriseDuration = 14f };
            var day = new DayCycleModel(s);
            Assert.AreEqual(0f, day.Phase(5.9f), 1e-5f);
            Assert.Greater(day.Phase(7f), 0f);
        }

        [Test]
        public void Fog_IsThin_ButThickensForTheSunrise_ThenClears()
        {
            var day = new DayCycleModel(Drop());
            Assert.AreEqual(420f, day.FogEnd(10f), 1e-3f, "thin fog during the night");
            Assert.AreEqual(420f, day.FogEnd(37.9f), 1e-3f, "build-up starts 10 s before the drop");
            Assert.That(day.FogEnd(43f), Is.InRange(181f, 419f), "thickening");
            Assert.AreEqual(180f, day.FogEnd(48f), 1e-3f, "thickest when the sun appears");
            Assert.That(day.FogEnd(54f), Is.InRange(181f, 419f), "clearing");
            Assert.AreEqual(420f, day.FogEnd(60.1f), 1e-3f, "thin again after the drop");
        }

        [Test]
        public void Streaming_UsesTheFarthestFog()
        {
            Assert.AreEqual(420f, FogModel.VisibleDistance(Drop()), 1e-3f, "the world is built as far as the thinnest fog");
        }

        [Test]
        public void GamePresets_SyncTheSunriseWithTheDrop()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(GameTuning)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var v = AssetDatabase.LoadAssetAtPath<GameTuning>(path).Visuals;
                // drop w utworze gry jest w 48. sekundzie — wschód strojony „na oko” w jego okolicy
                Assert.That(v.sunHorizonTime, Is.InRange(42f, 54f), $"{path}: sun on the horizon around the music drop (48 s)");
                Assert.Greater(v.fogEnd, 320f, $"{path}: thinner fog overall than before (320 m)");
                Assert.Less(v.fogSunriseEnd, v.fogEnd, $"{path}: thicker fog at the sunrise");
            }
        }
    }
}
