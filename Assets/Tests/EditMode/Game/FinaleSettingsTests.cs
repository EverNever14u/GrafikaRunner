using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class FinaleSettingsTests
    {
        [Test]
        public void Finish_IsAtTheTopOfTheMountain()
        {
            var s = new FinaleSettings { triggerBeforePeak = 5f };
            Assert.IsFalse(s.IsFinishReached(z: 4990f, trackLength: 5000f));
            Assert.IsTrue(s.IsFinishReached(z: 4995f, trackLength: 5000f));
            Assert.IsTrue(s.IsFinishReached(z: 5100f, trackLength: 5000f), "also after flying past the peak");
        }

        [Test]
        public void Warp_LandsShortlyBeforeTheMountain()
        {
            var d = new DebugSettings { warpDistanceBeforeMountain = 250f };
            Assert.AreEqual(4600f, d.WarpZ(mountainStart: 4850f), 1e-4f);
            Assert.AreEqual(10f, d.WarpZ(mountainStart: 100f, minZ: 10f), 1e-4f, "never before the start of a short track");
        }

        [Test]
        public void Cheats_AreOnByDefault_ForTesting()
        {
            Assert.IsTrue(new DebugSettings().cheatsEnabled);
        }
    }
}
