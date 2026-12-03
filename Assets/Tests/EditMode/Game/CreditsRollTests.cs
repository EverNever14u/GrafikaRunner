using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class CreditsRollTests
    {
        // napisy 600 px, „Dziękuję za grę” 100 px, odstęp 200 px, ekran 1000 px, 100 px/s
        static readonly CreditsRoll Roll = new CreditsRoll(contentHeight: 600f, finaleHeight: 100f, gap: 200f, viewHeight: 1000f, speed: 100f);

        [Test]
        public void Starts_BelowTheScreen()
        {
            Assert.AreEqual(-600f, Roll.RollBottomAt(0f), 1e-4f, "whole roll below the bottom edge");
            Assert.AreEqual(-900f, Roll.FinaleBottomAt(0f), 1e-4f, "thanks below the roll, after the gap");
        }

        [Test]
        public void ScrollsUp_AtConstantSpeed_Together()
        {
            Assert.AreEqual(-400f, Roll.RollBottomAt(2f), 1e-4f);
            Assert.AreEqual(-700f, Roll.FinaleBottomAt(2f), 1e-4f);
        }

        [Test]
        public void Thanks_StopsCentred()
        {
            Assert.AreEqual(13.5f, Roll.FinaleStopTime, 1e-4f, "(600 + 200 + 100/2 + 1000/2) / 100");
            Assert.AreEqual(450f, Roll.FinaleBottomAt(13.5f), 1e-4f, "centre of the thanks at the screen centre");
            Assert.AreEqual(450f, Roll.FinaleBottomAt(60f), 1e-4f, "stays on screen");
        }

        [Test]
        public void Roll_KeepsGoing_UntilItLeavesTheScreen()
        {
            Assert.AreEqual(16f, Roll.RollGoneTime, 1e-4f, "(600 + 1000) / 100 — bottom edge passes the top of the screen");
            Assert.AreEqual(1100f, Roll.RollBottomAt(17f), 1e-4f, "does not stop with the thanks");
        }

        [Test]
        public void Finishes_WhenTheThanksStoppedAndTheRollIsGone()
        {
            Assert.AreEqual(16f, Roll.Duration, 1e-4f);
            Assert.IsFalse(Roll.IsFinished(15.9f));
            Assert.IsTrue(Roll.IsFinished(16f));

            var shortScreen = new CreditsRoll(600f, 100f, 2000f, 1000f, 100f); // ogromny odstęp — dłużej czekamy na podziękowanie
            Assert.AreEqual(shortScreen.FinaleStopTime, shortScreen.Duration, 1e-4f);
        }

        [Test]
        public void YourTime_IsShownUnderTheThanks()
        {
            Assert.AreEqual("Twój czas: 1:23.4", GameTexts.YourTime(83.4f));
        }

        [Test]
        public void TimeAndHint_AppearTogether_OnlyAfterTheRollEnds()
        {
            Assert.AreEqual(0f, Roll.EndFade(0f), 1e-4f);
            Assert.AreEqual(0f, Roll.EndFade(15.9f), 1e-4f, "hidden while the credits still roll");
            Assert.AreEqual(0f, Roll.EndFade(16f), 1e-4f, "fades in from the end");
            Assert.That(Roll.EndFade(16.3f), Is.InRange(0.1f, 0.9f), "fading in");
            Assert.AreEqual(1f, Roll.EndFade(20f), 1e-4f, "fully visible");
        }
    }
}
