using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>
    /// Jeden akcent w UI — turkus dysz statku (ten sam co w modelu gracza). Przyciski bez kolorowych pasków: w spoczynku
    /// sam tekst, po najechaniu cienka neutralna linia; tylko główny przycisk ma mały turkusowy znacznik.
    /// </summary>
    public class UiPaletteTests
    {
        static float Hue(Color c)
        {
            Color.RGBToHSV(c, out float h, out _, out _);
            return h;
        }

        static float Saturation(Color c)
        {
            Color.RGBToHSV(c, out _, out float s, out _);
            return s;
        }

        [Test]
        public void Accent_IsTheEngineTurquoise()
        {
            Assert.AreEqual(Hue(ModelPalette.ShipEngine.Emission), Hue(UiPalette.Accent), 0.03f, "same hue as the ship engines");
            Color.RGBToHSV(UiPalette.Accent, out _, out float s, out float v);
            Assert.Greater(v, 0.7f, "bright enough on the night sky");
            Assert.That(s, Is.InRange(0.3f, 0.8f), "calm, not neon");
        }

        [Test]
        public void ButtonLine_IsNeutral_NotAColour()
        {
            Assert.Less(Saturation(UiPalette.ButtonLine), 0.1f);
            Assert.Greater(UiPalette.ButtonLine.a, 0.5f);
        }

        [Test]
        public void SecondaryButtons_HaveNoLineAtRest_PrimaryHasASmallMarker()
        {
            Assert.AreEqual(0f, UiPalette.ButtonLineRest);
            Assert.That(UiPalette.PrimaryMarkerWidth, Is.InRange(8f, 32f));
        }
    }
}
