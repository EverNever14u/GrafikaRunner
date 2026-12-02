using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class ShadowModelTests
    {
        [Test]
        public void Distance_ReachesAsFarAsTheFog()
        {
            var s = new VisualSettings { fogStart = 0f, fogEnd = 200f };
            Assert.AreEqual(200f, ShadowModel.Distance(s), 1e-4f, "long dune shadows up to where the fog hides everything");
        }

        [Test]
        public void Distance_IsCapped_ForPerformance()
        {
            var s = new VisualSettings { fogStart = 0f, fogEnd = 900f, shadowMaxDistance = 300f };
            Assert.AreEqual(300f, ShadowModel.Distance(s), 1e-4f);
        }

        [Test]
        public void Distance_IsNeverTiny()
        {
            var s = new VisualSettings { fogStart = 0f, fogEnd = 10f };
            Assert.GreaterOrEqual(ShadowModel.Distance(s), ShadowModel.MinDistance);
        }

        [Test]
        public void CascadeSplits_AreIncreasing_AndInsideTheShadowDistance()
        {
            foreach (float d in new[] { 50f, 120f, 200f, 300f })
            {
                Vector3 split = ShadowModel.CascadeSplits(d);
                Assert.Greater(split.x, 0f, $"d={d}");
                Assert.Greater(split.y, split.x, $"d={d}");
                Assert.Greater(split.z, split.y, $"d={d}");
                Assert.Less(split.z, 1f, $"d={d}");
            }
        }

        [Test]
        public void FirstCascade_ReachesFarEnough_ThatTheSharpnessChangeIsNotRightBehindTheShip()
        {
            // najostrzejsza kaskada sięga daleko (domyślnie 40 m) — przy 15 m zmiana ostrości była widoczna tuż za statkiem
            var s = new VisualSettings();
            Assert.GreaterOrEqual(s.shadowNearCascade, 35f);
            foreach (float d in new[] { 120f, 200f, 300f })
            {
                float firstMetres = ShadowModel.CascadeSplits(d, s.shadowNearCascade).x * d;
                Assert.AreEqual(s.shadowNearCascade, firstMetres, 0.5f, $"d={d}");
            }
        }

        [Test]
        public void FirstCascade_NeverTakesMostOfAShortShadowRange()
        {
            Vector3 split = ShadowModel.CascadeSplits(60f, 40f);
            Assert.LessOrEqual(split.x, 0.4f + 1e-4f, "the other cascades still have room");
            Assert.Greater(split.y, split.x);
        }
    }
}
