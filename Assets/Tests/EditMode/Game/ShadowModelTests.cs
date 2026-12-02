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
        public void FirstCascade_CoversTheShipSurroundings_AtAnyDistance()
        {
            // najostrzejsza kaskada zawsze obejmuje okolicę statku (cień statku i bliskich skał), niezależnie od zasięgu cieni
            foreach (float d in new[] { 120f, 200f, 300f })
            {
                float firstMetres = ShadowModel.CascadeSplits(d).x * d;
                Assert.That(firstMetres, Is.InRange(10f, 25f), $"d={d}");
            }
        }
    }
}
