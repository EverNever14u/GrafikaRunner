using System.IO;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Tools → To The Stars → Bake UI Sprites: generuje gładkie (wygładzone) grafiki przełącznika w opcjach — cienki okrąg
    /// (wyłączony) i pełną kropkę (włączony) — do Assets/Resources/UI (ładowane przez Ui.RingSprite / Ui.DotSprite).
    /// </summary>
    public static class UiSpriteBaker
    {
        const int Size = 64;
        const float Radius = 29f;      // zewnętrzny promień [px]
        const float Stroke = 4.5f;     // grubość okręgu [px] — przy 20 j. UI ok. 1.4 px
        const string Folder = "Assets/Resources/UI";

        [MenuItem("Tools/To The Stars/Bake UI Sprites")]
        public static void Bake()
        {
            Directory.CreateDirectory(Folder);
            Write("Ring", (d) => Mathf.Clamp01(Radius - d + 0.5f) * Mathf.Clamp01(d - (Radius - Stroke) + 0.5f));
            Write("Dot", (d) => Mathf.Clamp01(Radius - d + 0.5f));
            AssetDatabase.Refresh();
            foreach (var name in new[] { "Ring", "Dot" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"{Folder}/{name}.png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single; // jeden sprite na plik (Resources.Load<Sprite>)
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.isReadable = true; // testy sprawdzają kształt
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            Debug.Log("UI sprites baked: Resources/UI/Ring, Resources/UI/Dot");
        }

        static void Write(string name, System.Func<float, float> alphaAtDistance)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var c = (Size - 1) * 0.5f;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alphaAtDistance(d)));
            }
            File.WriteAllBytes($"{Folder}/{name}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
