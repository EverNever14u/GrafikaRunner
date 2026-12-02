using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ToTheStars.Tests.EditMode.Game
{
    /// <summary>Wygląd z postprocessingu (Etap 9c, krok 5): filmowe ACES, bloom na słońcu, chłodne cienie + ciepłe światła.</summary>
    public class PostProcessLookTests
    {
        const string ProfilePath = "Assets/Settings/PostProcessProfile.asset";

        static VolumeProfile Profile()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            Assert.IsNotNull(p, ProfilePath);
            return p;
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            Assert.IsTrue(p.TryGet(out T c) && c.active, typeof(T).Name + " active");
            return c;
        }

        [Test]
        public void Tonemapping_IsAces()
        {
            var t = Get<Tonemapping>(Profile());
            Assert.IsTrue(t.mode.overrideState);
            Assert.AreEqual(TonemappingMode.ACES, t.mode.value);
        }

        [Test]
        public void Bloom_CatchesTheHdrSun_ButNotTheSand()
        {
            var b = Get<Bloom>(Profile());
            Assert.That(b.threshold.value, Is.InRange(0.7f, 0.9f), "HDR sun and engine trails glow, lit sand (≤ 1) mostly not");
            Assert.Greater(b.intensity.value, 0f);
        }

        [Test]
        public void SplitToning_CoolShadows_WarmHighlights()
        {
            var s = Get<SplitToning>(Profile());
            Color shadows = s.shadows.value, highlights = s.highlights.value;
            Assert.IsTrue(s.shadows.overrideState && s.highlights.overrideState);
            Assert.Greater(shadows.b, shadows.r, "cool (teal) shadows");
            Assert.Greater(highlights.r, highlights.b, "warm highlights");
        }

        [Test]
        public void Build_KeepsTheLinearFogShaders()
        {
            // przy trybie „Automatic” Unity wycina z builda warianty shaderów z mgłą, jeśli mgła nie jest włączona w scenie
            // (my włączamy ją z kodu) — w buildzie nie było mgły. Tryb „Custom” z mgłą liniową zostawia je zawsze.
            var gs = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            Assert.AreEqual(1, gs.FindProperty("m_FogStripping").intValue, "Fog Modes: Custom");
            Assert.IsTrue(gs.FindProperty("m_FogKeepLinear").boolValue, "linear fog kept in builds");
        }

        [Test]
        public void PcShadows_HaveAHighResolutionShadowMap()
        {
            var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            Assert.IsNotNull(pc);
            Assert.GreaterOrEqual(pc.mainLightShadowmapResolution, 4096, "sharper cascades, less visible switching");
        }

        [Test]
        public void ColorGrading_IsHdr_InEveryPipelineAsset()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(ColorGradingMode.HighDynamicRange, asset.colorGradingMode, asset.name);
            }
        }
    }
}
