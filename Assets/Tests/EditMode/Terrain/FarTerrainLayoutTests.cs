using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class FarTerrainLayoutTests
    {
        [Test]
        public void Columns_CoverBothSides_FromTheNearEdgeToTheFog()
        {
            var spans = FarTerrainLayout.Columns(innerEdge: 100f, outerEdge: 420f, chunkWidth: 100f, overlap: 4f);
            var right = spans.Where(s => s.Min > 0f).OrderBy(s => s.Min).ToArray();
            var left = spans.Where(s => s.Max < 0f).OrderByDescending(s => s.Max).ToArray();

            Assert.AreEqual(right.Length, left.Length, "symmetric");
            Assert.AreEqual(96f, right[0].Min, 1e-4f, "starts slightly under the near chunks (no seam)");
            Assert.AreEqual(-96f, left[0].Max, 1e-4f);
            Assert.GreaterOrEqual(right.Last().Max, 420f);
            Assert.LessOrEqual(left.Last().Min, -420f);
            for (int i = 1; i < right.Length; i++) Assert.AreEqual(right[i - 1].Max, right[i].Min, 1e-4f, "contiguous");
        }

        [Test]
        public void Columns_NeverReachIntoTheNearArea_BeyondTheOverlap()
        {
            foreach (var s in FarTerrainLayout.Columns(100f, 600f, 100f, 4f))
                Assert.GreaterOrEqual(System.Math.Min(System.Math.Abs(s.Min), System.Math.Abs(s.Max)), 96f - 1e-4f);
        }

        [Test]
        public void Columns_NothingToBuild_WhenTheFogIsCloserThanTheNearEdge()
        {
            Assert.AreEqual(0, FarTerrainLayout.Columns(100f, 80f, 100f, 4f).Count);
        }

        [Test]
        public void Skirt_IsLowered_AtTheSeam_AndFlatFurtherOut()
        {
            Assert.Less(FarTerrainLayout.SkirtOffset(0f), -0.2f, "hidden under the detailed near chunks");
            Assert.AreEqual(0f, FarTerrainLayout.SkirtOffset(FarTerrainLayout.SkirtWidth), 1e-5f);
            Assert.AreEqual(0f, FarTerrainLayout.SkirtOffset(200f), 1e-5f);
            float previous = FarTerrainLayout.SkirtOffset(0f);
            for (float d = 0.5f; d <= FarTerrainLayout.SkirtWidth; d += 0.5f)
            {
                float o = FarTerrainLayout.SkirtOffset(d);
                Assert.GreaterOrEqual(o, previous - 1e-5f);
                previous = o;
            }
        }
    }
}
