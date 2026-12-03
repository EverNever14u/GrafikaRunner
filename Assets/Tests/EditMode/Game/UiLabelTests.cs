using NUnit.Framework;
using TMPro;
using ToTheStars.Runtime.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Etykiety (wersaliki, szeroki odstęp liter): litery nie mogą na siebie nachodzić — w „REKORD” K, O, R się zlepiały.</summary>
    public class UiLabelTests
    {
        GameObject canvas;

        [SetUp]
        public void SetUp()
        {
            canvas = new GameObject("TestCanvas", typeof(RectTransform));
            canvas.AddComponent<Canvas>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(canvas);

        [TestCase("Rekord")]
        [TestCase("Ostatni wynik")]
        [TestCase("Teleport")]
        public void SpacedLabel_LettersNeverTouch(string text)
        {
            var label = Ui.Label(canvas.transform, "Label", text, 14f, Vector2.zero, Vector2.zero, new Vector2(900f, 26f));
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.ForceMeshUpdate(true, true);
            var info = label.textInfo;
            for (int i = 1; i < info.characterCount; i++)
            {
                var a = info.characterInfo[i - 1];
                var b = info.characterInfo[i];
                if (!a.isVisible || !b.isVisible) continue;
                Assert.GreaterOrEqual(b.bottomLeft.x - a.topRight.x, 1f, $"'{a.character}{b.character}' in '{text}' touch or overlap");
            }
        }
    }
}
