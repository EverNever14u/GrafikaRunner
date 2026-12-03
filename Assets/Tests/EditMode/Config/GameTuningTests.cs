using NUnit.Framework;
using ToTheStars.Core.CameraRig;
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
