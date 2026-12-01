using NUnit.Framework;
using ToTheStars.Core.Player;

namespace ToTheStars.Tests.EditMode.Player
{
    /// <summary>
    /// Kliknięcia są wykrywane w Update (co klatkę), a symulacja odczytuje je w FixedUpdate (co krok fizyki).
    /// Bufor musi zapamiętać kliknięcie do najbliższego odczytu i oddać je dokładnie raz.
    /// </summary>
    public class InputEventLatchTests
    {
        [Test]
        public void PressedEvent_IsReturnedOnce()
        {
            var latch = new InputEventLatch();
            latch.PressDive();
            latch.PressDash(-1);

            var first = latch.Consume(0.5f);
            var second = latch.Consume(0.5f);

            Assert.IsTrue(first.DivePressed);
            Assert.AreEqual(-1, first.Dash);
            Assert.AreEqual(0.5f, first.Horizontal, 1e-6f);
            Assert.IsFalse(second.DivePressed);
            Assert.AreEqual(0, second.Dash);
        }

        [Test]
        public void ClickBetweenPhysicsSteps_IsNotLost()
        {
            var latch = new InputEventLatch();

            // klatka renderowania: kliknięcie; brak kroku fizyki w tej klatce
            latch.PressDive();
            // kolejna klatka: brak kliknięcia (przycisk już puszczony)
            // dopiero teraz krok fizyki
            Assert.IsTrue(latch.Consume(0f).DivePressed);
        }

        [Test]
        public void ManyClicksBeforeOneStep_GiveOneEvent_LastDashDirectionWins()
        {
            var latch = new InputEventLatch();
            latch.PressDash(1);
            latch.PressDash(-1);
            latch.PressDive();
            latch.PressDive();

            var e = latch.Consume(0f);

            Assert.AreEqual(-1, e.Dash);
            Assert.IsTrue(e.DivePressed);
            Assert.IsFalse(latch.Consume(0f).DivePressed);
        }
    }
}
