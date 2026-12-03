using TMPro;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Tools → To The Stars → Apply Menu Look: przestylowuje ISTNIEJĄCE UI w otwartej scenie według <see cref="UiPalette"/>
    /// (przyciski bez kolorowych pasków, jeden turkusowy akcent) i dodaje światło statku w menu, jeśli go brakuje.
    /// Niczego nie usuwa ani nie przebudowuje — pozycje i układ ustawione ręcznie w scenie zostają.
    /// </summary>
    public static class MenuLookApplier
    {
        static readonly Color OldAccent = new Color(1f, 0.84f, 0.68f);

        [MenuItem("Tools/To The Stars/Apply Menu Look")]
        public static void Apply()
        {
            int buttons = 0, accents = 0;
            foreach (var hover in Object.FindObjectsByType<UiHover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                RestyleButton(hover);
                buttons++;
            }

            foreach (var graphic in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (graphic.GetComponentInParent<UiHover>() != null) continue; // przyciski już zrobione
                if (!IsOldAccent(graphic.color)) continue;
                Undo.RecordObject(graphic, "Apply Menu Look");
                graphic.color = new Color(UiPalette.Accent.r, UiPalette.Accent.g, UiPalette.Accent.b, graphic.color.a);
                EditorUtility.SetDirty(graphic);
                accents++;
            }

            bool lightAdded = EnsureMenuLight();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"Menu look applied: {buttons} buttons, {accents} accents → turquoise" + (lightAdded ? ", menu ship light added" : ""));
        }

        static bool IsOldAccent(Color c) =>
            Mathf.Abs(c.r - OldAccent.r) < 0.02f && Mathf.Abs(c.g - OldAccent.g) < 0.02f && Mathf.Abs(c.b - OldAccent.b) < 0.02f;

        static void RestyleButton(UiHover hover)
        {
            var so = new SerializedObject(hover);
            var label = so.FindProperty("label").objectReferenceValue as TMP_Text;
            var line = so.FindProperty("line").objectReferenceValue as RectTransform;
            bool primary = label != null && label.font != null && label.font.name.Contains("Light");

            float rest = primary ? UiPalette.PrimaryMarkerWidth : UiPalette.ButtonLineRest;
            so.FindProperty("normalColor").colorValue = primary ? UiPalette.Ink : UiPalette.Muted;
            so.FindProperty("hoverColor").colorValue = UiPalette.Ink;
            so.FindProperty("lineNormal").floatValue = rest;
            so.ApplyModifiedProperties();

            if (line != null)
            {
                Undo.RecordObject(line, "Apply Menu Look");
                line.sizeDelta = new Vector2(rest, primary ? 2f : 1.5f);
                var image = line.GetComponent<Image>();
                if (image != null)
                {
                    Undo.RecordObject(image, "Apply Menu Look");
                    image.color = primary ? UiPalette.Accent : UiPalette.ButtonLine;
                    EditorUtility.SetDirty(image);
                }
                EditorUtility.SetDirty(line);
            }
            if (label != null)
            {
                Undo.RecordObject(label, "Apply Menu Look");
                label.color = primary ? UiPalette.Ink : UiPalette.Muted;
                EditorUtility.SetDirty(label);
            }
        }

        /// <summary>Ciepłe światło z góry, od strony kamery menu (dziecko PlayerShip) — tylko jeśli go jeszcze nie ma.</summary>
        static bool EnsureMenuLight()
        {
            if (Object.FindFirstObjectByType<MenuShipLight>(FindObjectsInactive.Include) != null) return false;
            var ship = GameObject.Find("PlayerShip");
            if (ship == null) { Debug.LogWarning("Apply Menu Look: no PlayerShip in the scene"); return false; }

            var go = new GameObject("MenuShipLight");
            Undo.RegisterCreatedObjectUndo(go, "Apply Menu Look");
            go.transform.SetParent(ship.transform, false);
            go.transform.localPosition = new Vector3(4.5f, 3.5f, 5.5f);
            go.transform.LookAt(ship.transform.position + Vector3.up * 0.6f);
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.color = new Color(1f, 0.82f, 0.62f);
            lamp.range = 22f;
            lamp.spotAngle = 42f;
            lamp.innerSpotAngle = 20f;
            lamp.shadows = LightShadows.None;
            go.AddComponent<MenuShipLight>();
            return true;
        }
    }
}
