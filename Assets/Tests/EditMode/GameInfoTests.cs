using NUnit.Framework;
using ToTheStars.Core;

namespace ToTheStars.Tests.EditMode
{
    public class GameInfoTests
    {
        [Test]
        public void Title_IsToTheStars()
        {
            Assert.AreEqual("To The Stars", GameInfo.Title);
        }
    }
}
