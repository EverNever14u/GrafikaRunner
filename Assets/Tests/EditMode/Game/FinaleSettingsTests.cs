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
        public void Cheats_AreOnByDefault_ForTesting()
        {
            Assert.IsTrue(new DebugSettings().cheatsEnabled);
        }
    }
}
