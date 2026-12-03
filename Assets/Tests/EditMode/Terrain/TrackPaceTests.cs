using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    /// <summary>Tempo trasy (Etap 10a): odstępy liczone w czasie reakcji, nie w metrach — szybciej lecisz, tym większe odstępy.</summary>
    public class TrackPaceTests
    {
        static readonly TrackPace Pace = new TrackPace(speedAtStart: 30f, speedAtEnd: 75f, trackLength: 10000f);

        [Test]
        public void Speed_GrowsLinearlyAlongTheTrack()
        {
            Assert.AreEqual(30f, Pace.SpeedAt(0f), 1e-4f);
            Assert.AreEqual(52.5f, Pace.SpeedAt(5000f), 1e-4f);
            Assert.AreEqual(75f, Pace.SpeedAt(10000f), 1e-4f);
            Assert.AreEqual(75f, Pace.SpeedAt(12000f), 1e-4f, "clamped past the end");
            Assert.AreEqual(30f, Pace.SpeedAt(-50f), 1e-4f, "clamped before the start");
        }

        [Test]
        public void Scale_IsOneAtTheStart_AndGrowsWithSpeed()
        {
            Assert.AreEqual(1f, Pace.Scale(0f), 1e-4f, "distances set in the preset are the distances at the start");
            Assert.AreEqual(2.5f, Pace.Scale(10000f), 1e-4f, "75 / 30 — the same reaction time at the end");
        }

        [Test]
        public void Distance_IsTheReactionTimeAtTheLocalSpeed()
        {
            Assert.AreEqual(90f, Pace.Distance(0f, 3f), 1e-4f);
            Assert.AreEqual(225f, Pace.Distance(10000f, 3f), 1e-4f);
        }

        [Test]
        public void Constant_KeepsMetreDistances()
        {
            Assert.AreEqual(1f, TrackPace.Constant.Scale(0f), 1e-4f);
            Assert.AreEqual(1f, TrackPace.Constant.Scale(1e6f), 1e-4f);
        }

        [Test]
        public void FollowsTheProgressionSettings()
        {
            var p = TrackPace.From(new ProgressionSettings { speedAtStart = 20f, speedAtEnd = 60f }, 4000f);
            Assert.AreEqual(3f, p.Scale(4000f), 1e-4f);
        }
    }
}
