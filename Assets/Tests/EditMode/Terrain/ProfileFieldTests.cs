using NUnit.Framework;
using ToTheStars.Core.Terrain;
using ToTheStars.Tests.EditMode.Player;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class ProfileFieldTests
    {
        [Test]
        public void Sample_IgnoresX_AndMatchesProfile()
        {
            var profile = new SineProfile(3f, 40f);
            var field = new ProfileField(profile, 12f);

            for (float z = 0f; z < 100f; z += 7f)
            foreach (float x in new[] { -10f, 0f, 10f })
            {
                var s = field.Sample(x, z);
                Assert.AreEqual(profile.Height(z), s.Height, 1e-6f);
                Assert.AreEqual(profile.Slope(z), s.DhDz, 1e-6f);
                Assert.AreEqual(0f, s.DhDx, 1e-6f);
            }
            Assert.AreEqual(12f, field.TrackHalfWidth, 1e-6f);
        }
    }
}
