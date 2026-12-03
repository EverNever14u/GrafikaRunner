using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>
    /// Jeden język materiałów (Etap 9g): gracz = światło (jasny kadłub, turkus tylko w dyszach), przeciwnicy = ciemność
    /// (grafit z jednym ciepłym czerwonym światłem), skały = pustynia (piaskowiec z koloru piasku). Bez konkurujących,
    /// nasyconych kolorów.
    /// </summary>
    public class ModelPaletteTests
    {
        static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        static float Saturation(Color c)
        {
            Color.RGBToHSV(c, out _, out float s, out _);
            return s;
        }

        static readonly Color Sand = new Color(0.81f, 0.55f, 0.26f);

        [Test]
        public void Player_IsLight()
        {
            Assert.Greater(Luminance(ModelPalette.ShipHull.Base), 0.75f, "bright hull — the player is the light in the scene");
            Assert.GreaterOrEqual(ModelPalette.ShipHull.Base.r, ModelPalette.ShipHull.Base.b, "warm ivory, not cold blue-white");
            Assert.Less(Luminance(ModelPalette.ShipCanopy.Base), 0.1f, "smoked canopy");
        }

        [Test]
        public void Enemies_AreDark()
        {
            foreach (var c in new[] { ModelPalette.EnemyBody, ModelPalette.EnemyAccent, ModelPalette.DroneBody })
            {
                Assert.Less(Luminance(c.Base), 0.12f, "dark silhouettes against the sand");
                Assert.LessOrEqual(c.Smoothness, 0.35f, "matte, not plastic");
            }
        }

        [Test]
        public void Enemies_ShareOneWarmDangerLight()
        {
            Color e = ModelPalette.EnemyLight.Emission;
            Assert.Greater(e.maxColorComponent, 1.5f, "HDR → bloom");
            Assert.Greater(e.r, e.g * 2f, "red-amber");
            Assert.Greater(e.r, e.b * 4f);
            Assert.Greater(ModelPalette.EnemyBlink.r, ModelPalette.EnemyBlink.g * 2f, "blinking uses the same warm red");
            Assert.GreaterOrEqual(ModelPalette.EnemyBlinkMinimum, 0.5f, "the danger light breathes, never goes dark (night readability)");
        }

        [Test]
        public void NoCompetingSaturatedColours_OnlyTheEnginesAndTheDangerLightGlow()
        {
            foreach (var c in new[] { ModelPalette.ShipHull, ModelPalette.ShipAccent, ModelPalette.EnemyBody,
                         ModelPalette.EnemyAccent, ModelPalette.DroneBody })
                Assert.Less(Saturation(c.Base), 0.25f, "calm, desaturated surfaces");
        }

        [Test]
        public void Rocks_AreSandstone_FromTheSandColour()
        {
            Color stone = ModelPalette.Sandstone(Sand);
            Assert.Greater(stone.r, stone.g, "same warm family as the sand");
            Assert.Greater(stone.g, stone.b);
            Assert.That(Luminance(stone) / Luminance(Sand), Is.InRange(0.6f, 0.9f), "a bit darker than the sand — still readable");
            Assert.Less(Saturation(stone), Saturation(Sand), "calmer than the sand");
        }
    }
}
