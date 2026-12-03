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
        public void Speed_InKilometresPerHour()
        {
            Assert.AreEqual("180 km/h", GameTexts.Speed(50f));
        }
    }
}
