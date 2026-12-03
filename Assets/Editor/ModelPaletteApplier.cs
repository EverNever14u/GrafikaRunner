using ToTheStars.Core.Game;
using ToTheStars.Runtime.Obstacles;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Wpisuje <see cref="ModelPalette"/> do materiałów modeli (statek, przeciwnicy, skały) i do świateł przeciwników w prefabach.
    /// Zmienia tylko kolory / wykończenie — siatek i prefabów poza kolorem światła nie rusza.
    /// </summary>
    public static class ModelPaletteApplier
    {
        const string Materials = "Assets/Materials";

        [MenuItem("Tools/To The Stars/Apply Model Palette")]
        public static void Apply()
        {
            Set("ShipHull", ModelPalette.ShipHull);
            Set("ShipAccent", ModelPalette.ShipAccent);
            Set("ShipCanopy", ModelPalette.ShipCanopy);
            Set("ShipEngine", ModelPalette.ShipEngine);
            Set("EnemyBody", ModelPalette.EnemyBody);
            Set("EnemyAccent", ModelPalette.EnemyAccent);
            Set("DroneBody", ModelPalette.DroneBody);
            Set("EnemyLightRed", ModelPalette.EnemyLight);
            Set("EnemyLightOrange", ModelPalette.EnemyLight);

            var sand = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Sand.mat");
            if (sand != null)
                Set("Rock", new ModelMaterial(ModelPalette.Sandstone(sand.GetColor("_BaseColor")), ModelPalette.SandstoneSmoothness));

            foreach (var prefab in new[] { "Assets/Models/Enemies/Drone.prefab", "Assets/Models/Enemies/Crawler.prefab" })
                SetBlink(prefab, ModelPalette.EnemyBlink);

            AssetDatabase.SaveAssets();
            Debug.Log("Model palette applied: ship = light, enemies = dark + one warm light, rocks = sandstone.");
        }

        /// <summary>Kolor i wykończenie materiału z palety (URP Lit).</summary>
        public static void Apply(Material m, ModelMaterial p)
        {
            m.SetColor("_BaseColor", p.Base);
            if (m.HasProperty("_Color")) m.SetColor("_Color", p.Base);
            m.SetFloat("_Smoothness", p.Smoothness);
            if (p.Emissive)
            {
                m.SetColor("_EmissionColor", p.Emission);
                // URP przy walidacji materiału (zapis, import) włącza _EMISSION tylko, gdy flaga GI jest emisyjna —
                // z „None” po cichu gasił emisję (światła przeciwników i dysze były matowe)
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.EnableKeyword("_EMISSION");
            }
        }

        static void Set(string name, ModelMaterial p)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/{name}.mat");
            if (m == null) { Debug.LogWarning($"Apply Model Palette: missing material {name}"); return; }
            Apply(m, p);
            EditorUtility.SetDirty(m);
        }

        static void SetBlink(string prefabPath, Color emission)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var blink = root.GetComponent<BlinkingLight>();
                if (blink == null) return;
                var so = new SerializedObject(blink);
                so.FindProperty("color").colorValue = emission; // kolor i minimalna jasność — częstotliwość i submesh zostają
                so.FindProperty("minimum").floatValue = ModelPalette.EnemyBlinkMinimum;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
