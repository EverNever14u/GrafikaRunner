using NUnit.Framework;
using ToTheStars.Core.Game;

namespace ToTheStars.Tests.EditMode.Game
{
    public class GameTextsTests
    {
        [Test]
        public void Time_IsFormattedAsMinutesSecondsTenths()
        {
            Assert.AreEqual("1:23.4", GameTexts.Time(83.44f));
            Assert.AreEqual("0:05.0", GameTexts.Time(5f));
            Assert.AreEqual("12:00.0", GameTexts.Time(720f));
        }

        [Test]
        public void CrashResult_InPolish()
        {
            Assert.AreEqual("Rozbity na 42% trasy", GameTexts.Result(RunResult.Crashed(0.424f, 30f), wasRecord: false));
        }

        [Test]
        public void WinResult_InPolish_WithRecord()
        {
            Assert.AreEqual("Ucieczka udana! Czas: 1:35.0", GameTexts.Result(RunResult.Escaped(95f), wasRecord: false));
            Assert.AreEqual("Ucieczka udana! Czas: 1:35.0 — nowy rekord!", GameTexts.Result(RunResult.Escaped(95f), wasRecord: true));
        }

        [Test]
        public void BestTime_InPolish()
        {
            Assert.AreEqual("Rekord: 1:20.0", GameTexts.BestTime(80f));
            Assert.AreEqual("Rekord: —", GameTexts.BestTime(null));
        }

        [Test]
        public void Speed_InKilometresPerHour()
        {
            Assert.AreEqual("180 km/h", GameTexts.Speed(50f));
        }
    }
}
