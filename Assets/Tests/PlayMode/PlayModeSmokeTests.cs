using System.Collections;
using NUnit.Framework;
using ToTheStars.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class PlayModeSmokeTests
    {
        [UnityTest]
        public IEnumerator PlayMode_AdvancesFrames_AndSeesCoreAssembly()
        {
            int startFrame = Time.frameCount;
            yield return null;

            Assert.Greater(Time.frameCount, startFrame);
            Assert.AreEqual("To The Stars", GameInfo.Title);
        }
    }
}
