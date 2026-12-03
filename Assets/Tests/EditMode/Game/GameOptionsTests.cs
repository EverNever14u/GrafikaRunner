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

        [Test]
        public void MusicVolume_IsFullByDefault_SavedAndClamped()
        {
            var store = new MemoryStore();
            var options = new GameOptions(store);
            Assert.AreEqual(1f, options.MusicVolume, 1e-5f);
            options.MusicVolume = 0.35f;
            Assert.AreEqual(0.35f, new GameOptions(store).MusicVolume, 1e-5f, "remembered between runs");
            options.MusicVolume = 2f;
            Assert.AreEqual(1f, options.MusicVolume, 1e-5f);
            options.MusicVolume = -1f;
            Assert.AreEqual(0f, options.MusicVolume, 1e-5f);
        }

        [Test]
        public void VolumeText_IsAPercent()
        {
            Assert.AreEqual("35%", GameTexts.Volume(0.35f));
            Assert.AreEqual("100%", GameTexts.Volume(1f));
            Assert.AreEqual("0%", GameTexts.Volume(0f));
        }
    }
}
