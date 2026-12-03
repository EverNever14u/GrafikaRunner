using NUnit.Framework;
using ToTheStars.Runtime.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Okrąg i kropka przełącznika w opcjach — gładkie (wygładzone krawędzie) grafiki w Resources.</summary>
    public class UiSpriteTests
    {
        [Test]
        public void Ring_IsAThinCircle_HollowInside()
        {
            var ring = Ui.RingSprite;
            Assert.IsNotNull(ring, "Resources/UI/Ring");
            var tex = ring.texture;
            int c = tex.width / 2;
            Assert.Less(tex.GetPixel(c, c).a, 0.05f, "hollow");
            Assert.Greater(MaxAlongRadius(tex), 0.9f, "a visible stroke");
            Assert.Less(StrokeWidth(tex), tex.width * 0.12f, "thin");
        }

        [Test]
        public void Dot_IsAFilledCircle()
        {
            var dot = Ui.DotSprite;
            Assert.IsNotNull(dot, "Resources/UI/Dot");
            var tex = dot.texture;
            int c = tex.width / 2;
            Assert.Greater(tex.GetPixel(c, c).a, 0.95f, "filled");
            Assert.Less(tex.GetPixel(1, 1).a, 0.05f, "round — corners empty");
        }

        static float MaxAlongRadius(Texture2D tex)
        {
            float max = 0f;
            for (int x = tex.width / 2; x < tex.width; x++) max = Mathf.Max(max, tex.GetPixel(x, tex.height / 2).a);
            return max;
        }

        static int StrokeWidth(Texture2D tex)
        {
            int n = 0;
            for (int x = tex.width / 2; x < tex.width; x++) if (tex.GetPixel(x, tex.height / 2).a > 0.5f) n++;
            return n;
        }
    }
}
