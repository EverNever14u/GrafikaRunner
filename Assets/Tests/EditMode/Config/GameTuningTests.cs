using NUnit.Framework;
using ToTheStars.Core.CameraRig;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;
using ToTheStars.Runtime.Config;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Config
{
    public class GameTuningTests
    {
        GameTuning tuning;

        [SetUp]
        public void SetUp() => tuning = ScriptableObject.CreateInstance<GameTuning>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(tuning);

        [Test]
        public void NewTuning_HasDefaultValues_ForEverySection()
        {
            Assert.IsNotNull(tuning.Terrain);
            Assert.IsNotNull(tuning.Banks);
            Assert.IsNotNull(tuning.Motion);
            Assert.IsNotNull(tuning.Boost);
            Assert.IsNotNull(tuning.Camera);
            Assert.IsNotNull(tuning.ShipVisual);
            Assert.AreEqual(new ToTheStars.Core.Ship.ShipVisualSettings().hoverHeight, tuning.ShipVisual.hoverHeight);
            Assert.AreEqual(BoostType.Progressive, tuning.BoostType);
            Assert.IsNotNull(tuning.Progression);
            Assert.AreEqual(new DuneFieldSettings().singlesPer10000m2, tuning.Terrain.singlesPer10000m2);
            Assert.AreEqual(new MotionSettings().maxSpeed, tuning.Motion.maxSpeed);
            Assert.AreEqual(new CameraRigSettings().baseFov, tuning.Camera.baseFov);
        }

        [Test]
        public void NewTuning_IsValid()
        {
            Assert.IsTrue(tuning.IsValid(out string error), error);
        }

        [Test]
        public void InvalidTerrain_IsReportedWithMessage()
        {
            tuning.Terrain.trackHalfWidth = 0f;

            Assert.IsFalse(tuning.IsValid(out string error));
            StringAssert.Contains("trackHalfWidth", error);
        }

        [Test]
        public void NotifyChanged_RaisesChangedEvent()
        {
            int calls = 0;
            tuning.Changed += _ => calls++;

            tuning.NotifyChanged();

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void TuningAssetsInProject_AreAllValid()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(GameTuning));
            Assert.Greater(guids.Length, 0, "expected at least one GameTuning preset asset");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameTuning>(path);
                Assert.IsTrue(asset.IsValid(out string error), $"{path}: {error}");
            }
        }

        /// <summary>Etap 10a: dłuższa, bardziej zręcznościowa trasa — mniej drobnych wydm, unik nadąża za prędkością.</summary>
        [Test]
        public void TuningAssetsInProject_AreArcadePaced()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(GameTuning)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<GameTuning>(path);

                Assert.GreaterOrEqual(t.Terrain.trackLength, 9000f, $"{path}: a longer run (~3 min)");
                Assert.LessOrEqual(t.Terrain.singlesPer10000m2, 4f, $"{path}: fewer small dunes");
                Assert.LessOrEqual(t.Terrain.singleMinPer10000m2, 1.5f, $"{path}: fewer small dunes");

                // prędkość boczna rośnie z prędkością do przodu aż do końca trasy — unik nie słabnie przy dużej prędkości
                var m = t.Motion;
                Assert.GreaterOrEqual(m.lateralMaxMultiplier, t.Progression.speedAtEnd / m.lateralReferenceSpeed - 1e-3f,
                    $"{path}: lateral speed keeps up with the top speed");
            }
        }

        /// <summary>
        /// Etap 14: znacznie trudniej — gęsto od startu (nie dopiero na końcu), trudność rośnie wcześniej, mało spokojnych
        /// sekcji, szybsze crawlery, węższe przerwy w ścianach. Końcówka dalej wyraźnie trudniejsza od początku.
        /// </summary>
        [Test]
        public void TuningAssetsInProject_AreHard_FromTheStart()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(GameTuning)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<GameTuning>(path);
                var o = t.Obstacles;
                var e = t.Encounters;

                Assert.GreaterOrEqual(o.rocksPer10000m2Start, 8f, $"{path}: many rocks from the start");
                Assert.GreaterOrEqual(e.drones.per100mStart, 3.5f, $"{path}: many drones from the start");
                Assert.GreaterOrEqual(e.crawlers.per100mStart, 3f, $"{path}: many crawlers from the start");
                Assert.LessOrEqual(o.difficultyExponent, 1.3f, $"{path}: difficulty grows early, not only at the very end");
                Assert.LessOrEqual(e.sections.weightsAtStart.calm, 0.2f, $"{path}: few calm sections");
                Assert.GreaterOrEqual(e.sections.calm.rocks, 0.7f, $"{path}: calm sections are not empty");
                Assert.LessOrEqual(e.crawlers.periodMax, 3.5f, $"{path}: faster crawlers");
                Assert.LessOrEqual(e.walls.gapWidth, 10f, $"{path}: narrower wall gaps");

                // końcówka (ostatnie 20%) dalej ≥ 2× gęstsza niż początek (pierwsze 20%)
                float early = ObstacleSettings.Ramp(0.1f, o.difficultyExponent), late = ObstacleSettings.Ramp(0.9f, o.difficultyExponent);
                float Ratio(float start, float end) => (start + (end - start) * late) / (start + (end - start) * early);
                Assert.GreaterOrEqual(Ratio(o.rocksPer10000m2Start, o.rocksPer10000m2End), 2f, $"{path}: rocks ramp");
                Assert.GreaterOrEqual(Ratio(e.drones.per100mStart, e.drones.per100mEnd), 2f, $"{path}: drones ramp");
                Assert.GreaterOrEqual(Ratio(e.crawlers.per100mStart, e.crawlers.per100mEnd), 2f, $"{path}: crawlers ramp");
            }
        }

        /// <summary>
        /// Mgła w grze (Default): zaczyna się od statku, ale normalnie jest rzadka (koniec ≥ 600 m); na dropach gęstnieje
        /// jak dotąd — najmocniej o wschodzie (180 m), słabiej przy wietrze (280 m).
        /// </summary>
        [Test]
        public void DefaultPreset_FogIsThin_ButThickensForBothDrops()
        {
            var v = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/Tuning/Default.asset").Visuals;
            Assert.AreEqual(0f, v.fogStart, "fog starts at the ship");
            Assert.GreaterOrEqual(v.fogEnd, 600f, "thin fog the rest of the time");
            Assert.AreEqual(180f, v.fogSunriseEnd, "sunrise drop unchanged");
            Assert.AreEqual(280f, v.fogWindEnd, "wind drop unchanged");
        }

        /// <summary>Po starcie chwila spokoju: pas bez przeszkód na co najmniej ~6 s jazdy z prędkością startową.</summary>
        [Test]
        public void TuningAssetsInProject_GiveAQuietStart_WithoutObstacles()
        {
            const float quietSeconds = 6f;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(GameTuning)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<GameTuning>(path);
                float needed = t.Progression.speedAtStart * quietSeconds;
                Assert.GreaterOrEqual(t.Obstacles.startClearance, needed,
                    $"{path}: no obstacles for the first {quietSeconds} s ({needed} m at {t.Progression.speedAtStart} m/s)");

                // generator naprawdę nie stawia niczego w tym pasie (skały, ściany, drony, crawlery)
                var field = new DuneField(t.Terrain, 1, TrackPace.From(t.Progression, t.Terrain.trackLength));
                var layout = new ObstacleLayoutGenerator(t.Obstacles, t.Encounters, field, t.Obstacles.startClearance,
                    t.Terrain.DuneZoneEnd, 1, t.Motion.gravity).Generate();
                float first = float.MaxValue;
                foreach (var r in layout.Rocks) first = Mathf.Min(first, r.Z - r.RadiusZ);
                foreach (var d in layout.Drones) first = Mathf.Min(first, d.MinZ);
                foreach (var c in layout.Crawlers) first = Mathf.Min(first, c.MinZ);
                Assert.GreaterOrEqual(first, needed - 1e-3f, $"{path}: first obstacle at {first:F0} m");
            }
        }

        /// <summary>Przy pełnym przechyle koniec skrzydła nie może schodzić pod piasek (wcześniej przy 28° „zatapiał się”).</summary>
        [Test]
        public void TuningAssetsInProject_MaxBank_KeepsTheWingTipsAboveTheSand()
        {
            var parts = ToTheStars.Core.Ship.ShipMeshBuilder.Build(1f);
            var vertices = new System.Collections.Generic.List<Vector3>();
            foreach (var part in new[] { parts.Hull, parts.Accent, parts.Canopy, parts.Engines })
                if (part != null) vertices.AddRange(part.vertices);

            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(GameTuning)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var s = AssetDatabase.LoadAssetAtPath<GameTuning>(path).ShipVisual;
                var roll = Quaternion.Euler(0f, 0f, s.maxBankAngle);
                float lowest = float.MaxValue;
                foreach (var v in vertices) lowest = Mathf.Min(lowest, (roll * v).y);
                float aboveSand = s.hoverHeight - s.bobAmplitude + lowest; // najniższy punkt przy najniższym bujaniu
                Assert.GreaterOrEqual(aboveSand, 0.12f, $"{path}: wing tip {aboveSand:F2} m above flat sand at {s.maxBankAngle}°");
            }
        }
    }
}
