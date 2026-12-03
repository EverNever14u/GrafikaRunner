using System.Collections.Generic;
using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class ScoreKeeperTests
    {
        class MemoryStore : IKeyValueStore
        {
            public readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
            public bool HasKey(string key) => Floats.ContainsKey(key);
            public float GetFloat(string key, float fallback) => Floats.TryGetValue(key, out var v) ? v : fallback;
            public void SetFloat(string key, float value) => Floats[key] = value;
            public void DeleteKey(string key) => Floats.Remove(key);
            public void Save() { }
        }

        [Test]
        public void NoResultsYet()
        {
            var keeper = new ScoreKeeper(new MemoryStore());
            Assert.IsFalse(keeper.LastResult.HasValue);
            Assert.IsFalse(keeper.BestTime.HasValue);
        }

        [Test]
        public void CrashResult_IsRemembered_AcrossInstances()
        {
            var store = new MemoryStore();
            new ScoreKeeper(store).Record(RunResult.Crashed(progress: 0.42f, time: 30f));

            var last = new ScoreKeeper(store).LastResult.Value;
            Assert.IsFalse(last.Won);
            Assert.AreEqual(0.42f, last.Progress, 1e-5f);
            Assert.IsFalse(new ScoreKeeper(store).BestTime.HasValue, "a crash is not a record");
        }

        [Test]
        public void Win_SetsBestTime_OnlyWhenFaster()
        {
            var store = new MemoryStore();
            var keeper = new ScoreKeeper(store);

            Assert.IsTrue(keeper.Record(RunResult.Escaped(time: 95f)), "first win is a record");
            Assert.IsFalse(keeper.Record(RunResult.Escaped(time: 100f)), "slower - not a record");
            Assert.AreEqual(95f, keeper.BestTime.Value, 1e-5f);
            Assert.IsTrue(keeper.Record(RunResult.Escaped(time: 80f)));
            Assert.AreEqual(80f, new ScoreKeeper(store).BestTime.Value, 1e-5f);
        }

        [Test]
        public void LastResult_RemembersWhetherItWasARecord()
        {
            var store = new MemoryStore();
            new ScoreKeeper(store).Record(RunResult.Escaped(time: 95f));
            Assert.IsTrue(new ScoreKeeper(store).LastWasRecord);
            new ScoreKeeper(store).Record(RunResult.Escaped(time: 99f));
            Assert.IsFalse(new ScoreKeeper(store).LastWasRecord);
        }

        [Test]
        public void Progress_IsClamped()
        {
            Assert.AreEqual(1f, RunResult.Crashed(1.7f, 1f).Progress, 1e-5f);
            Assert.AreEqual(0f, RunResult.Crashed(-0.2f, 1f).Progress, 1e-5f);
        }
    }
}
