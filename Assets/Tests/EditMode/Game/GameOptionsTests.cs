using System.Collections.Generic;
using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class GameOptionsTests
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
        public void CheatOption_IsOnByDefault_AndSaved()
        {
            var store = new MemoryStore();
            var options = new GameOptions(store);
            Assert.IsTrue(options.CheatEnabled);

            options.CheatEnabled = false;
            Assert.IsFalse(new GameOptions(store).CheatEnabled, "remembered between runs");
        }

        [Test]
        public void Cheat_Works_OnlyWhenAllowedByPreset_AndEnabledInOptions()
        {
            var options = new GameOptions(new MemoryStore());
            Assert.IsTrue(options.CheatActive(presetAllows: true));
            Assert.IsFalse(options.CheatActive(presetAllows: false), "preset can disable it completely (release build)");

            options.CheatEnabled = false;
            Assert.IsFalse(options.CheatActive(presetAllows: true));
        }
    }
}
