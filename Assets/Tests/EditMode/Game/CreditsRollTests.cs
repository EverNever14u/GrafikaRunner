using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class CreditsRollTests
    {
        // napisy 600 px, ekran 1000 px, 100 px/s
        static readonly CreditsRoll Roll = new CreditsRoll(contentHeight: 600f, viewHeight: 1000f, speed: 100f);

        [Test]
        public void Starts_BelowTheScreen()
        {
            Assert.AreEqual(-600f, Roll.BottomAt(0f), 1e-4f, "whole text below the bottom edge");
        }

        [Test]
        public void ScrollsUp_AtConstantSpeed()
        {
            Assert.AreEqual(-400f, Roll.BottomAt(2f), 1e-4f);
        }

        [Test]
        public void StopsWithTheLastLineInTheMiddle()
        {
            Assert.AreEqual(11f, Roll.Duration, 1e-4f, "(600 + 1000/2) / 100");
            Assert.AreEqual(500f, Roll.BottomAt(11f), 1e-4f);
            Assert.AreEqual(500f, Roll.BottomAt(30f), 1e-4f, "Thanks for playing stays on screen");
            Assert.IsFalse(Roll.IsFinished(10.9f));
            Assert.IsTrue(Roll.IsFinished(11f));
        }
    }
}
