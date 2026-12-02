using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Mgła liniowa Unity (RenderSettings) w kolorze horyzontu: od fogStart do fogEnd, dalej wszystko w kolorze nieba.</summary>
    public class FogModelTests
    {
        [Test]
        public void Amount_IsLinear_FromStartToEnd()
        {
            Assert.AreEqual(0f, FogModel.Amount(10f, 20f, 200f), 1e-5f);
            Assert.AreEqual(0f, FogModel.Amount(20f, 20f, 200f), 1e-5f);
            Assert.AreEqual(0.5f, FogModel.Amount(110f, 20f, 200f), 1e-5f);
            Assert.AreEqual(1f, FogModel.Amount(200f, 20f, 200f), 1e-5f);
            Assert.AreEqual(1f, FogModel.Amount(900f, 20f, 200f), 1e-5f);
        }

        [Test]
        public void VisibleDistance_IsTheFogEnd()
        {
            Assert.AreEqual(200f, FogModel.VisibleDistance(new VisualSettings { fogStart = 0f, fogEnd = 200f }), 1e-5f);
            Assert.AreEqual(300f, FogModel.VisibleDistance(new VisualSettings { fogStart = 300f, fogEnd = 100f }), 1e-5f,
                "never shorter than the fog start");
        }

        [Test]
        public void StreamingDistance_ZeroExtra_EndsExactlyWhereTheFogHidesEverything()
        {
            Assert.AreEqual(200f, FogModel.StreamingDistance(200f, 0f), 1e-5f);
        }

        [Test]
        public void StreamingDistance_ExtraGoesBeyondTheFog()
        {
            Assert.AreEqual(400f, FogModel.StreamingDistance(200f, 200f), 1e-5f);
        }

        [Test]
        public void StreamingDistance_IsNeverCloserThanTheFog()
        {
            Assert.AreEqual(200f, FogModel.StreamingDistance(200f, -150f), 1e-5f, "objects must not pop up inside the visible range");
        }
    }
}
