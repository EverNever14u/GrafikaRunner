using NUnit.Framework;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Obstacles;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Materiały i światła modeli w projekcie mają kolory z <see cref="ModelPalette"/> (Tools → Apply Model Palette).</summary>
    public class ModelMaterialsTests
    {
        static Material Mat(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{name}.mat");
            Assert.IsNotNull(m, name);
            return m;
        }

        static void AssertColor(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 2e-3f, what + " r");
            Assert.AreEqual(expected.g, actual.g, 2e-3f, what + " g");
            Assert.AreEqual(expected.b, actual.b, 2e-3f, what + " b");
        }

        [Test]
        public void Materials_UseThePalette()
        {
            AssertColor(ModelPalette.ShipHull.Base, Mat("ShipHull").GetColor("_BaseColor"), "ShipHull");
            AssertColor(ModelPalette.ShipAccent.Base, Mat("ShipAccent").GetColor("_BaseColor"), "ShipAccent");
            AssertColor(ModelPalette.ShipCanopy.Base, Mat("ShipCanopy").GetColor("_BaseColor"), "ShipCanopy");
            AssertColor(ModelPalette.EnemyBody.Base, Mat("EnemyBody").GetColor("_BaseColor"), "EnemyBody");
            AssertColor(ModelPalette.EnemyAccent.Base, Mat("EnemyAccent").GetColor("_BaseColor"), "EnemyAccent");
            AssertColor(ModelPalette.DroneBody.Base, Mat("DroneBody").GetColor("_BaseColor"), "DroneBody");
            foreach (var light in new[] { "EnemyLightRed", "EnemyLightOrange" })
                AssertColor(ModelPalette.EnemyLight.Emission, Mat(light).GetColor("_EmissionColor"), light);
            Color sand = Mat("Sand").GetColor("_BaseColor");
            AssertColor(ModelPalette.Sandstone(sand), Mat("Rock").GetColor("_BaseColor"), "Rock");
        }

        [Test]
        public void GlowingMaterials_HaveEmissionEnabled()
        {
            // bez słowa kluczowego _EMISSION URP nie rysuje emisji — światła przeciwników i dysze byłyby matowe (tak było)
            foreach (var name in new[] { "EnemyLightRed", "EnemyLightOrange", "ShipEngine" })
                Assert.IsTrue(Mat(name).IsKeywordEnabled("_EMISSION"), name + " emission on");
        }

        [Test]
        public void EnemyBlinkingLights_UseThePalette()
        {
            foreach (var path in new[] { "Assets/Models/Enemies/Drone.prefab", "Assets/Models/Enemies/Crawler.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, path);
                var blink = prefab.GetComponent<BlinkingLight>();
                Assert.IsNotNull(blink, path);
                AssertColor(ModelPalette.EnemyBlink, blink.Emission, path);
                Assert.AreEqual(ModelPalette.EnemyBlinkMinimum, blink.Minimum, 1e-4f, path + " minimum brightness");
            }
        }
    }
}
