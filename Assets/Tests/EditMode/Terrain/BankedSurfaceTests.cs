using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class BankedSurfaceTests
    {
        class SlopedField : ITerrainField
        {
            public float TrackHalfWidth => 36f;
            public float Height(float x, float z) => 0.1f * z + 0.01f * x;
            public TerrainSample Sample(float x, float z) => new TerrainSample(Height(x, z), 0.01f, 0.1f);
        }

        static BankSettings Banks() => new BankSettings
        {
            bankWidth = 25f,
            bankHeight = 8f,
            noiseAmplitude = 3f,
            noiseScale = 0.08f
        };

        static float Field(float x, float z) => 0.1f * z + 0.01f * x;

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new BankedSurface(null, Banks(), 1));
            Assert.Throws<ArgumentNullException>(() => new BankedSurface(new SlopedField(), null, 1));
        }

        [Test]
        public void Height_InsideTrack_EqualsFieldHeight()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            for (float x = -36f; x <= 36f; x += 4.5f)
            for (float z = 0f; z < 200f; z += 9f)
                Assert.AreEqual(Field(x, z), s.Height(x, z), 1e-5f, $"x={x} z={z}");
        }

        [Test]
        public void Height_OutsideTrack_IsNeverBelowField()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            for (float x = -90f; x <= 90f; x += 0.9f)
            for (float z = 0f; z < 200f; z += 3.1f)
                Assert.GreaterOrEqual(s.Height(x, z), Field(x, z) - 1e-5f, $"x={x} z={z}");
        }

        [Test]
        public void Height_FarOutsideTrack_RisesIntoBanks()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            Assert.GreaterOrEqual(s.Height(36f + 25f, 50f) - Field(61f, 50f), 8f - 1e-4f);
            Assert.GreaterOrEqual(s.Height(-70f, 50f) - Field(-70f, 50f), 8f - 1e-4f);
        }

        [Test]
        public void Height_IsContinuousAtTrackEdge()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 5);

            Assert.AreEqual(s.Height(36f, 40f), s.Height(36.01f, 40f), 1e-2f);
            Assert.AreEqual(s.Height(-36f, 40f), s.Height(-36.01f, 40f), 1e-2f);
        }

        [Test]
        public void Height_SameSeed_IsDeterministic()
        {
            var a = new BankedSurface(new SlopedField(), Banks(), 99);
            var b = new BankedSurface(new SlopedField(), Banks(), 99);

            for (float x = -80f; x <= 80f; x += 3.3f)
                Assert.AreEqual(a.Height(x, 77f), b.Height(x, 77f), 1e-6f);
        }

        [Test]
        public void IsOnTrack_ReflectsFieldHalfWidth()
        {
            var s = new BankedSurface(new SlopedField(), Banks(), 1);

            Assert.IsTrue(s.IsOnTrack(0f));
            Assert.IsTrue(s.IsOnTrack(-36f));
            Assert.IsFalse(s.IsOnTrack(36.5f));
        }

        // ---------- dalekie wydmy za skarpami (Etap 9c, krok 6) ----------

        static BankSettings FarBanks(float height) => new BankSettings
        {
            bankWidth = 25f, bankHeight = 8f, noiseAmplitude = 3f, noiseScale = 0.08f,
            farDuneHeight = height, farDuneWavelength = 150f, farDuneBlend = 80f
        };

        [Test]
        public void FarDunes_DoNotChangeTheTrackOrTheBank()
        {
            var with = new BankedSurface(new SlopedField(), FarBanks(25f), 5);
            var without = new BankedSurface(new SlopedField(), FarBanks(0f), 5);
            for (float x = -61f; x <= 61f; x += 1.7f)
            for (float z = 0f; z < 300f; z += 7f)
                Assert.AreEqual(without.Height(x, z), with.Height(x, z), 1e-5f, $"x={x} z={z}");
        }

        [Test]
        public void FarDunes_RiseBeyondTheBank_OnBothSides()
        {
            var with = new BankedSurface(new SlopedField(), FarBanks(25f), 5);
            var without = new BankedSurface(new SlopedField(), FarBanks(0f), 5);
            foreach (float side in new[] { -1f, 1f })
            {
                float min = float.MaxValue, max = float.MinValue;
                for (float x = 250f; x <= 400f; x += 10f)
                for (float z = 0f; z < 1500f; z += 13f)
                {
                    float extra = with.Height(side * x, z) - without.Height(side * x, z);
                    Assert.GreaterOrEqual(extra, -1e-4f, "dunes are added on top, never dig holes");
                    min = Mathf.Min(min, extra);
                    max = Mathf.Max(max, extra);
                }
                Assert.Greater(max - min, 0.4f * 25f, $"side {side}: real dunes, not a flat plateau");
                Assert.LessOrEqual(max, 25f + 1e-3f);
            }
        }

        [Test]
        public void FarDunes_BlendInSmoothly_AfterTheBank()
        {
            var s = new BankedSurface(new SlopedField(), FarBanks(25f), 5);
            for (float x = 61f; x <= 150f; x += 0.5f)
            {
                float step = Mathf.Abs(s.Height(x + 0.05f, 120f) - s.Height(x, 120f));
                Assert.Less(step, 0.1f, $"x={x}: no cliffs or seams");
            }
        }

        [Test]
        public void FarDunes_AlsoGrowBeyondTheEndOfTheWorld_AcrossTheWholeWidth()
        {
            const float end = 300f;
            var with = new BankedSurface(new SlopedField(), FarBanks(25f), 5, farDunesFromZ: end);
            var without = new BankedSurface(new SlopedField(), FarBanks(0f), 5, farDunesFromZ: end);

            for (float x = -30f; x <= 30f; x += 6f)
                Assert.AreEqual(without.Height(x, end - 1f), with.Height(x, end - 1f), 1e-5f, "the track before is unchanged");

            float min = float.MaxValue, max = float.MinValue;
            for (float x = -30f; x <= 30f; x += 3f)
            for (float z = end + 150f; z < end + 600f; z += 11f)
            {
                float extra = with.Height(x, z) - without.Height(x, z);
                Assert.GreaterOrEqual(extra, -1e-4f);
                min = Mathf.Min(min, extra);
                max = Mathf.Max(max, extra);
            }
            Assert.Greater(max - min, 0.4f * 25f, "dunes in the background behind the ramp");
        }

        [Test]
        public void Banks_FadeOut_BeyondTheEndOfTheWorld_NoCorridorBehindTheRamp()
        {
            const float end = 300f;
            var s = new BankedSurface(new SlopedField(), FarBanks(0f), 5, farDunesFromZ: end); // same skarpy, bez wydm
            Assert.Greater(s.Height(70f, end - 10f) - Field(70f, end - 10f), 7.9f, "banks along the track as before");
            float far = end + 80f + 10f; // za strefą przejścia (farDuneBlend = 80)
            Assert.AreEqual(Field(70f, far), s.Height(70f, far), 1e-3f, "open desert behind the ramp, no bank walls");
            Assert.AreEqual(Field(-50f, far), s.Height(-50f, far), 1e-3f);
        }

        [Test]
        public void FarDunes_ZeroHeight_LeavesTheBankPlateau()
        {
            var flat = new BankedSurface(new SlopedField(), FarBanks(0f), 5);
            for (float x = 100f; x <= 300f; x += 23f)
            {
                float aboveField = flat.Height(x, 40f) - Field(x, 40f);
                Assert.That(aboveField, Is.InRange(8f - 1e-4f, 8f + 3f + 1e-4f), $"x={x}: bank height + noise only");
            }
        }
    }
}
