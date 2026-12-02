using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class GameStateMachineTests
    {
        static FinaleSettings Settings() => new FinaleSettings { creditsDelay = 5f };

        [Test]
        public void Starts_InPlaying()
        {
            Assert.AreEqual(GameState.Playing, new GameStateMachine(Settings()).State);
        }

        [Test]
        public void ReachingFinish_StartsLaunch_ThenCredits_ThenFinished()
        {
            var sm = new GameStateMachine(Settings());
            sm.SetCreditsDuration(10f);

            Assert.IsTrue(sm.ReachFinish());
            Assert.AreEqual(GameState.Launching, sm.State);

            sm.Tick(4.9f);
            Assert.AreEqual(GameState.Launching, sm.State);
            sm.Tick(0.2f);
            Assert.AreEqual(GameState.Credits, sm.State);
            Assert.AreEqual(0.1f, sm.TimeInState, 1e-4f, "leftover time carries over");

            sm.Tick(9.85f);
            Assert.AreEqual(GameState.Credits, sm.State);
            sm.Tick(0.1f);
            Assert.AreEqual(GameState.Finished, sm.State);
        }

        [Test]
        public void TimeSinceLaunch_KeepsGrowing_ThroughCredits()
        {
            var sm = new GameStateMachine(Settings());
            sm.ReachFinish();
            sm.Tick(3f);
            sm.Tick(4f);
            Assert.AreEqual(7f, sm.TimeSinceLaunch, 1e-4f);
        }

        [Test]
        public void Crash_OnlyWhilePlaying()
        {
            var sm = new GameStateMachine(Settings());
            Assert.IsTrue(sm.Crash());
            Assert.AreEqual(GameState.Crashed, sm.State);
            Assert.IsFalse(sm.ReachFinish(), "no finale after a crash");

            var won = new GameStateMachine(Settings());
            won.ReachFinish();
            Assert.IsFalse(won.Crash(), "nothing can crash the ship during the finale");
            Assert.AreEqual(GameState.Launching, won.State);
        }

        [Test]
        public void Finish_IsTriggeredOnlyOnce()
        {
            var sm = new GameStateMachine(Settings());
            Assert.IsTrue(sm.ReachFinish());
            Assert.IsFalse(sm.ReachFinish());
        }

        [Test]
        public void Changed_FiresOnEveryTransition()
        {
            var sm = new GameStateMachine(Settings());
            sm.SetCreditsDuration(1f);
            int count = 0;
            GameState last = GameState.Playing;
            sm.Changed += s => { count++; last = s; };

            sm.ReachFinish();
            sm.Tick(5f);
            sm.Tick(1f);

            Assert.AreEqual(3, count);
            Assert.AreEqual(GameState.Finished, last);
        }

        [Test]
        public void WithMenu_StartsInMenu_AndStartRunBeginsPlaying()
        {
            var sm = new GameStateMachine(Settings(), startInMenu: true);
            Assert.AreEqual(GameState.Menu, sm.State);
            Assert.IsFalse(sm.ReachFinish(), "no finale from the menu");
            Assert.IsFalse(sm.Crash(), "no crash from the menu");

            Assert.IsTrue(sm.StartRun());
            Assert.AreEqual(GameState.Playing, sm.State);
            Assert.IsFalse(sm.StartRun(), "only once");
        }

        [Test]
        public void Tick_InPlaying_DoesNothing()
        {
            var sm = new GameStateMachine(Settings());
            sm.Tick(100f);
            Assert.AreEqual(GameState.Playing, sm.State);
        }
    }
}
