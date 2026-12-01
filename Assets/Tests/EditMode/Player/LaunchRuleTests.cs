using NUnit.Framework;
using ToTheStars.Core.Player;

namespace ToTheStars.Tests.EditMode.Player
{
    public class LaunchRuleTests
    {
        [Test]
        public void RequiredVerticalAcceleration_IsChangeOfVerticalSpeedOverTime()
        {
            Assert.AreEqual(-50f, LaunchRule.RequiredVerticalAcceleration(5f, 4f, 0.02f), 1e-4f);
        }

        [Test]
        public void ShouldLaunch_TerrainFallsAwayFasterThanGravity_True()
        {
            Assert.IsTrue(LaunchRule.ShouldLaunch(-25f, 20f));
        }

        [Test]
        public void ShouldLaunch_TerrainFallsAwaySlowerThanGravity_False()
        {
            Assert.IsFalse(LaunchRule.ShouldLaunch(-15f, 20f));
        }

        [Test]
        public void ShouldLaunch_InValley_False()
        {
            Assert.IsFalse(LaunchRule.ShouldLaunch(30f, 20f));
        }
    }
}
