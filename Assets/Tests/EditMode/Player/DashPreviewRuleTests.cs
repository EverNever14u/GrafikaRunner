using NUnit.Framework;
using ToTheStars.Core.Player;

namespace ToTheStars.Tests.EditMode.Player
{
    /// <summary>Kiedy pokazywać hologramy podglądu teleportu (poprawki po grze: nie w menu, chwila przerwy po teleporcie).</summary>
    public class DashPreviewRuleTests
    {
        static bool Show(bool previewHeld = true, bool ready = true, bool held = false, bool crashed = false, bool frozen = false,
            float sinceDash = float.PositiveInfinity) =>
            DashPreviewRule.ShouldShow(previewHeld, ready, held, crashed, frozen, sinceDash, DashPreviewRule.HideAfterDash);

        [Test]
        public void Shows_WhileShiftIsHeld_DuringTheRun()
        {
            Assert.IsTrue(Show());
            Assert.IsFalse(Show(previewHeld: false));
        }

        [Test]
        public void Hidden_InTheMenu_WhileTheShipWaits()
        {
            Assert.IsFalse(Show(held: true), "Shift in the menu must not show holograms");
        }

        [Test]
        public void Hidden_AfterACrash_OrWhenFrozen()
        {
            Assert.IsFalse(Show(crashed: true));
            Assert.IsFalse(Show(frozen: true));
            Assert.IsFalse(Show(ready: false));
        }

        [Test]
        public void Hidden_ForAMoment_AfterTeleport_ThenBack()
        {
            Assert.AreEqual(0.2f, DashPreviewRule.HideAfterDash, 1e-5f);
            Assert.IsFalse(Show(sinceDash: 0f), "right after the teleport");
            Assert.IsFalse(Show(sinceDash: 0.19f));
            Assert.IsTrue(Show(sinceDash: 0.2f), "back while Shift is still held");
        }

        [Test]
        public void TimeSinceDash_ComesFromTheCooldown()
        {
            Assert.AreEqual(float.PositiveInfinity, DashPreviewRule.TimeSinceDash(cooldownLeft: 0f, cooldown: 3f));
            Assert.AreEqual(0.5f, DashPreviewRule.TimeSinceDash(2.5f, 3f), 1e-5f);
            Assert.AreEqual(float.PositiveInfinity, DashPreviewRule.TimeSinceDash(1f, 0f), "no cooldown — no info");
        }
    }
}
