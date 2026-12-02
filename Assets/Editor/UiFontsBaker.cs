using TMPro;
using ToTheStars.Runtime.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Tworzy zasoby czcionek interfejsu (TextMeshPro) z plików Manrope w Assets/Fonts/Manrope:
    /// font asset (atlas dynamiczny, wstępnie wypełniony znakami ASCII + polskimi) i materiał z miękkim cieniem.
    /// Zasoby trafiają do Resources/Fonts &amp; Materials, skąd ładuje je <see cref="Ui"/>.
    /// </summary>
    public static class UiFontsBaker
    {
        const string SourceFolder = "Assets/Fonts/Manrope/";
        const string OutputFolder = "Assets/Fonts/Manrope/Resources/Fonts & Materials/";

        const string Charset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ—–·…„”“’‘°×←→↑↓";

        [MenuItem("Tools/To The Stars/Create UI Fonts")]
        public static void Create()
        {
            foreach (var weight in new[] { UiWeight.Light, UiWeight.Medium })
                Bake(Ui.FontFileName(weight));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void Bake(string baseName)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFolder + baseName + ".ttf");
            if (font == null)
            {
                Debug.LogError("Create UI Fonts: missing " + SourceFolder + baseName + ".ttf");
                return;
            }

            string assetName = baseName + " SDF";
            string assetPath = OutputFolder + assetName + ".asset";
            AssetDatabase.DeleteAsset(assetPath);

            var asset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, assetPath);

            var atlas = asset.atlasTexture;
            atlas.name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
            asset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            if (!asset.TryAddCharacters(Charset, out string missing))
                Debug.LogWarning($"Create UI Fonts: {assetName} has no glyphs for: {missing}");
            EditorUtility.SetDirty(asset);

            // miękki cień pod literami — czytelność na jasnym niebie i piasku, bez „taniego” obrysu
            string shadowPath = OutputFolder + assetName + Ui.ShadowSuffix + ".mat";
            AssetDatabase.DeleteAsset(shadowPath);
            var shadow = new Material(asset.material) { name = assetName + Ui.ShadowSuffix };
            shadow.EnableKeyword("UNDERLAY_ON");
            shadow.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.45f));
            shadow.SetFloat("_UnderlayOffsetX", 0f);
            shadow.SetFloat("_UnderlayOffsetY", -0.15f);
            shadow.SetFloat("_UnderlayDilate", 0.15f);
            shadow.SetFloat("_UnderlaySoftness", 0.75f);
            AssetDatabase.CreateAsset(shadow, shadowPath);

            Debug.Log($"Create UI Fonts: {assetPath} ({asset.characterTable.Count} characters)");
        }
    }
}
