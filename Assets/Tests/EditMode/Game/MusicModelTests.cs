using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Muzyka (Etap 11): utwór menu w menu, utwór gry od startu jazdy — zsynchronizowany z czasem jazdy (drop = wschód).</summary>
    public class MusicModelTests
    {
        [Test]
        public void Menu_PlaysTheMenuTrack()
        {
            Assert.AreEqual(MusicTrack.Menu, MusicModel.TrackFor(GameState.Menu, runTime: 0f));
        }

        [Test]
        public void RunTrack_StartsWithTheRunClock()
        {
            Assert.AreEqual(MusicTrack.None, MusicModel.TrackFor(GameState.Playing, runTime: 0f), "camera still flying in — silence");
            Assert.AreEqual(MusicTrack.Run, MusicModel.TrackFor(GameState.Playing, runTime: 0.02f));
        }

        [Test]
        public void RunTrack_ContinuesThroughTheFinaleAndCredits()
        {
            foreach (var state in new[] { GameState.Launching, GameState.Credits, GameState.Finished })
                Assert.AreEqual(MusicTrack.Run, MusicModel.TrackFor(state, runTime: 200f), state.ToString());
        }

        [Test]
        public void Crash_FadesTheMusicOut()
        {
            Assert.AreEqual(MusicTrack.None, MusicModel.TrackFor(GameState.Crashed, runTime: 30f));
        }

        [Test]
        public void RunTrack_IsResynced_OnlyWhenItDriftsAway()
        {
            Assert.IsFalse(MusicModel.NeedsResync(audioTime: 10f, runTime: 10.05f, clipLength: 180f), "small jitter is fine");
            Assert.IsTrue(MusicModel.NeedsResync(10f, 10.3f, 180f), "drift — jump to the run time");
            Assert.IsFalse(MusicModel.NeedsResync(180f, 200f, 180f), "past the end of the track — nothing to sync");
        }

        [Test]
        public void Volume_FadesTowardsTheTarget()
        {
            Assert.AreEqual(0.5f, MusicModel.Fade(0f, 1f, dt: 0.5f, fadeTime: 1f), 1e-5f);
            Assert.AreEqual(1f, MusicModel.Fade(0.9f, 1f, 0.5f, 1f), 1e-5f, "clamped at the target");
            Assert.AreEqual(0f, MusicModel.Fade(0.2f, 0f, 0.5f, 1f), 1e-5f);
            Assert.AreEqual(1f, MusicModel.Fade(0f, 1f, 0.1f, 0f), 1e-5f, "no fade = instant");
        }

        [Test]
        public void RunPlaylist_SecondTrackFollowsTheFirst_ThenSilence()
        {
            var lengths = new[] { 175f, 160f };
            Assert.AreEqual((0, 10f), MusicModel.RunPlaylistAt(10f, lengths));
            Assert.AreEqual((0, 174.5f), MusicModel.RunPlaylistAt(174.5f, lengths));
            Assert.AreEqual((1, 5f), MusicModel.RunPlaylistAt(180f, lengths), "second track starts when the first ends");
            Assert.AreEqual((-1, 0f), MusicModel.RunPlaylistAt(335f, lengths), "after the second — silence");
            Assert.AreEqual((-1, 0f), MusicModel.RunPlaylistAt(400f, lengths));
        }

        [Test]
        public void RunPlaylist_SkipsMissingTracks()
        {
            Assert.AreEqual((1, 3f), MusicModel.RunPlaylistAt(3f, new[] { 0f, 100f }), "an empty slot is skipped");
            Assert.AreEqual((-1, 0f), MusicModel.RunPlaylistAt(3f, new float[0]));
        }

        [Test]
        public void RunClock_IsFollowedOnlyWhileDriving()
        {
            // po starcie z rampy statek jest zamrożony — czas jazdy stoi; muzyka nie może się do niego cofać (zacinała się)
            Assert.IsTrue(MusicModel.FollowsRunClock(GameState.Playing));
            foreach (var state in new[] { GameState.Launching, GameState.Credits, GameState.Finished, GameState.Menu, GameState.Crashed })
                Assert.IsFalse(MusicModel.FollowsRunClock(state), state.ToString());
        }
    }
}
