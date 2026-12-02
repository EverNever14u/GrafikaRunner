using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class HudModelTests
    {
        [Test]
        public void Progress_FromStartToMountainTop()
        {
            Assert.AreEqual(0f, HudModel.Progress(z: 0f, trackLength: 5000f), 1e-5f);
            Assert.AreEqual(0.5f, HudModel.Progress(2500f, 5000f), 1e-5f);
            Assert.AreEqual(1f, HudModel.Progress(5200f, 5000f), 1e-5f);
            Assert.AreEqual(0f, HudModel.Progress(-10f, 5000f), 1e-5f);
        }

        [Test]
        public void DashCharge_FillsUpDuringCooldown()
        {
            Assert.AreEqual(1f, HudModel.DashCharge(cooldownLeft: 0f, cooldown: 3f), 1e-5f, "ready");
            Assert.AreEqual(0f, HudModel.DashCharge(3f, 3f), 1e-5f, "just used");
            Assert.AreEqual(0.5f, HudModel.DashCharge(1.5f, 3f), 1e-5f);
            Assert.AreEqual(1f, HudModel.DashCharge(0f, 0f), 1e-5f, "no cooldown configured");
        }

        [Test]
        public void DashLabel_InPolish()
        {
            Assert.AreEqual("Teleport gotowy", HudModel.DashLabel(0f));
            Assert.AreEqual("Teleport za 1.5 s", HudModel.DashLabel(1.46f));
        }
    }
}
