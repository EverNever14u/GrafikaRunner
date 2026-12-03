using System.Collections.Generic;
using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>
    /// Rekordy (Etap 12): przejazd z nieśmiertelnością nie liczy się do rekordu; przed pierwszą ucieczką rekordem jest najdalszy
    /// przejechany % trasy; rekord da się wyczyścić w opcjach; komunikaty na końcu gry.
    /// </summary>
    public class RecordRulesTests
    {
        class MemoryStore : IKeyValueStore
        {
            readonly Dictionary<string, float> values = new Dictionary<string, float>();
            public bool HasKey(string key) => values.ContainsKey(key);
            public float GetFloat(string key, float fallback) => values.TryGetValue(key, out var v) ? v : fallback;
            public void SetFloat(string key, float value) => values[key] = value;
            public void DeleteKey(string key) => values.Remove(key);
            public void Save() { }
        }

        [Test]
        public void AssistedEscape_DoesNotCountAsRecord()
        {
            var scores = new ScoreKeeper(new MemoryStore());
            Assert.IsFalse(scores.Record(RunResult.Escaped(120f), assisted: true));
            Assert.IsNull(scores.BestTime, "no record from an immortal run");
            Assert.IsTrue(scores.LastWasAssisted);
            Assert.IsFalse(scores.LastWasRecord);
            Assert.AreEqual(120f, scores.LastResult.Value.Time, 1e-4f, "the run is still shown as the last result");
        }

        [Test]
        public void AssistedRun_DoesNotBeatAnExistingRecord()
        {
            var scores = new ScoreKeeper(new MemoryStore());
            scores.Record(RunResult.Escaped(200f));
            scores.Record(RunResult.Escaped(100f), assisted: true);
            Assert.AreEqual(200f, scores.BestTime.Value, 1e-4f);
            Assert.IsTrue(scores.Record(RunResult.Escaped(150f)), "a fair run still beats it");
            Assert.IsFalse(scores.LastWasAssisted);
        }

        [Test]
        public void BeforeTheFirstEscape_TheRecordIsTheFarthestProgress()
        {
            var scores = new ScoreKeeper(new MemoryStore());
            Assert.IsNull(scores.BestProgress);
            Assert.IsTrue(scores.Record(RunResult.Crashed(0.42f, 30f)), "first crash is a record (farthest so far)");
            Assert.IsFalse(scores.Record(RunResult.Crashed(0.30f, 20f)));
            Assert.IsTrue(scores.Record(RunResult.Crashed(0.55f, 40f)));
            Assert.AreEqual(0.55f, scores.BestProgress.Value, 1e-4f);
            scores.Record(RunResult.Crashed(0.9f, 70f), assisted: true);
            Assert.AreEqual(0.55f, scores.BestProgress.Value, 1e-4f, "assisted progress does not count either");
        }

        [Test]
        public void BestText_IsTheTime_OrThePercent()
        {
            Assert.AreEqual("—", GameTexts.Best(null, null));
            Assert.AreEqual("55%", GameTexts.Best(null, 0.55f), "no escape yet → farthest progress, just the percent");
            Assert.AreEqual("2:05.0", GameTexts.Best(125f, 0.55f), "an escape time beats any percent");
        }

        [Test]
        public void ResetRecords_ClearsTheBestTimeAndProgress()
        {
            var scores = new ScoreKeeper(new MemoryStore());
            scores.Record(RunResult.Crashed(0.5f, 30f));
            scores.Record(RunResult.Escaped(150f));
            scores.ResetRecords();
            Assert.IsNull(scores.BestTime);
            Assert.IsNull(scores.BestProgress);
            Assert.IsTrue(scores.Record(RunResult.Escaped(400f)), "any escape is a record again");
        }

        [Test]
        public void MenuResult_IsJustThePercentOrTheTime()
        {
            // minimalizm: w menu sama wartość, bez „Rozbity na … trasy — nowy rekord!”
            Assert.AreEqual("1%", GameTexts.ResultValue(RunResult.Crashed(0.012f, 5f)));
            Assert.AreEqual("42%", GameTexts.ResultValue(RunResult.Crashed(0.424f, 30f)));
            Assert.AreEqual("1:35.0", GameTexts.ResultValue(RunResult.Escaped(95f)));
        }

        [Test]
        public void FinishNote_RecordOrNotCounted()
        {
            Assert.AreEqual("Nowy rekord!", GameTexts.FinishNote(wasRecord: true, assisted: false));
            StringAssert.Contains("nie wlicza się do rekordu", GameTexts.FinishNote(wasRecord: false, assisted: true));
            Assert.AreEqual("", GameTexts.FinishNote(wasRecord: false, assisted: false));
        }

        [Test]
        public void Invincibility_TogglesWithO_AndMarksTheRunAssisted()
        {
            var assist = new RunAssist();
            Assert.IsFalse(assist.Invincible);
            Assert.IsFalse(assist.Used);
            Assert.IsTrue(assist.ToggleInvincibility(), "first O → on");
            Assert.IsFalse(assist.ToggleInvincibility(), "second O → off");
            Assert.IsFalse(assist.Invincible);
            Assert.IsTrue(assist.Used, "once used, the run stays assisted");
            assist.EnableInvincibility();
            Assert.IsTrue(assist.Invincible);
        }

        [Test]
        public void Credits_ShowTheTimeFirst_ThenThePressAnyKeyHint()
        {
            var roll = new CreditsRoll(600f, 100f, 200f, 1000f, 100f); // koniec przewijania po 16 s
            Assert.AreEqual(0f, roll.HintFade(16.5f), 1e-4f, "hint waits while the time fades in");
            Assert.Greater(roll.EndFade(16.5f), 0.5f, "time already appearing");
            Assert.AreEqual(0f, roll.HintFade(16f + CreditsRoll.HintDelay), 1e-4f, "hint starts after the delay");
            Assert.AreEqual(1f, roll.HintFade(16f + CreditsRoll.HintDelay + 5f), 1e-4f);
            Assert.GreaterOrEqual(CreditsRoll.HintDelay, 1f);
        }


        [Test]
        public void HudNote_SaysTheRunIsNotCounted()
        {
            StringAssert.Contains("nie liczy się do rekordu", GameTexts.NotCountedNote);
        }

        [Test]
        public void HasRecord_OnlyWhenThereIsSomethingToClear()
        {
            var scores = new ScoreKeeper(new MemoryStore());
            Assert.IsFalse(scores.HasRecord);
            scores.Record(RunResult.Crashed(0.2f, 10f));
            Assert.IsTrue(scores.HasRecord, "a percent record");
            scores.ResetRecords();
            Assert.IsFalse(scores.HasRecord);
            scores.Record(RunResult.Escaped(100f), assisted: true);
            Assert.IsFalse(scores.HasRecord, "an assisted run sets no record");
        }
    }
}
