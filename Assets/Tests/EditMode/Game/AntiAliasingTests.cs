using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering.Universal;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>
    /// Anty-aliasing (Etap 9i): low-poly to same ostre krawędzie geometrii — MSAA wygładza je najlepiej i bez rozmycia
    /// (w przeciwieństwie do FXAA/SMAA) i bez smug przy szybkim ruchu (w przeciwieństwie do TAA).
    /// </summary>
    public class AntiAliasingTests
    {
        static UniversalRenderPipelineAsset Asset(string name)
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/{name}.asset");
            Assert.IsNotNull(a, name);
            return a;
        }

        [Test]
        public void Pc_Uses4xMsaa() => Assert.AreEqual(4, Asset("PC_RPAsset").msaaSampleCount);

        [Test]
        public void Mobile_Uses2xMsaa() => Assert.AreEqual(2, Asset("Mobile_RPAsset").msaaSampleCount);
    }
}
