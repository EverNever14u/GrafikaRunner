using System;
using TMPro;
using ToTheStars.Core.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>PlayerPrefs jako magazyn wyników i opcji.</summary>
    public class PlayerPrefsStore : IKeyValueStore
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>Grubość kroju interfejsu (Manrope).</summary>
    public enum UiWeight { Light, Medium }

    /// <summary>
    /// Pomocnik do budowania interfejsu (uGUI + TextMeshPro) w kodzie — scena nie wymaga ręcznego ustawiania UI.
    /// Styl: minimalistyczny — krój Manrope, jasny tekst z miękkim cieniem, rozstrzelone etykiety wersalikami,
    /// cienkie linie zamiast paneli, przyciski jako sam tekst z podkreśleniem.
    /// </summary>
    public static class Ui
    {
        public const float ReferenceHeight = 1080f;
        /// <summary>Margines od krawędzi ekranu.</summary>
        public const float Margin = 112f;

        public static readonly Color Ink = UiPalette.Ink;
        public static readonly Color Muted = UiPalette.Muted;
        public static readonly Color Faint = new Color(1f, 1f, 1f, 0.16f);
        /// <summary>Jedyny akcent UI — turkus dysz statku.</summary>
        public static readonly Color Accent = UiPalette.Accent;
        public static readonly Color Scrim = new Color(0.02f, 0.025f, 0.04f, 0.82f);

        /// <summary>Odstęp liter w etykietach (1/100 em).</summary>
        public const float LabelTracking = 38f;

        public const string FontFolder = "Fonts & Materials/";
        public const string ShadowSuffix = " - Shadow";

        public static string FontFileName(UiWeight weight) => weight == UiWeight.Light ? "Manrope-Light" : "Manrope-Medium";

        public static TMP_FontAsset Font(UiWeight weight) =>
            Resources.Load<TMP_FontAsset>(FontFolder + FontFileName(weight) + " SDF");

        static Material ShadowMaterial(UiWeight weight) =>
            Resources.Load<Material>(FontFolder + FontFileName(weight) + " SDF" + ShadowSuffix);

        public static Canvas Canvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, ReferenceHeight);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Tekst w kroju Manrope z miękkim cieniem (domyślnie Light, kolor <see cref="Ink"/>).</summary>
        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 position,
            Vector2 box, TextAlignmentOptions alignment = TextAlignmentOptions.Center, UiWeight weight = UiWeight.Light)
        {
            var rect = Rect(parent, name, anchor, position, box);
            var t = rect.gameObject.AddComponent<TextMeshProUGUI>();
            var font = Font(weight);
            if (font != null)
            {
                t.font = font;
                var shadow = ShadowMaterial(weight);
                if (shadow != null) t.fontSharedMaterial = shadow;
            }
            t.text = text;
            t.fontSize = size;
            t.alignment = alignment;
            t.color = Ink;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>
        /// Wyłącza kerning (dosuwanie par liter) — przy rozstrzelonych wersalikach nic nie daje, a tabela kerningu Manrope w atlasie
        /// dynamicznym ma za mocne pary (np. K-O, O-R): w „REKORD” litery nachodziły na siebie.
        /// </summary>
        public static void NoKerning(TMP_Text t) => t.fontFeatures = new System.Collections.Generic.List<UnityEngine.TextCore.OTL_FeatureTag>();

        /// <summary>Mała etykieta: Medium, wersaliki, szeroki odstęp liter, przygaszona (bez kerningu).</summary>
        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 position,
            Vector2 box, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var t = Text(parent, name, text, size, anchor, position, box, alignment, UiWeight.Medium);
            t.fontStyle = FontStyles.UpperCase;
            t.characterSpacing = LabelTracking;
            NoKerning(t);
            t.color = Muted;
            return t;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Cienka linia (separator, podkreślenie).</summary>
        public static RectTransform Hairline(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color) =>
            Panel(parent, name, anchor, position, size, color).rectTransform;

        /// <summary>
        /// Przycisk jako sam tekst wersalikami z linią pod spodem — po najechaniu / zaznaczeniu tekst się rozjaśnia,
        /// a linia wydłuża (<see cref="UiHover"/>). <paramref name="alignment"/> wyznacza też stronę, z której rośnie linia.
        /// </summary>
        public static Button TextButton(Transform parent, string name, string label, float fontSize, UiWeight weight,
            Vector2 anchor, Vector2 position, Vector2 size, TextAlignmentOptions alignment, float lineHover)
        {
            var image = Panel(parent, name, anchor, position, size, Color.clear);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            float side = alignment == TextAlignmentOptions.Right ? 1f : alignment == TextAlignmentOptions.Left ? 0f : 0.5f;
            var text = Text(image.transform, "Label", label, fontSize, new Vector2(side, 0.5f), new Vector2(0f, 6f), size,
                alignment, weight);
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = weight == UiWeight.Light ? 14f : LabelTracking;
            NoKerning(text);
            text.textWrappingMode = TextWrappingModes.NoWrap;

            // główny przycisk (krój Light) — mały turkusowy znacznik; drugorzędne — bez linii, neutralna linia po najechaniu
            bool primary = weight == UiWeight.Light;
            float rest = primary ? UiPalette.PrimaryMarkerWidth : UiPalette.ButtonLineRest;
            var line = Hairline(image.transform, "Line", new Vector2(side, 0f), Vector2.zero, new Vector2(rest, primary ? 2f : 1.5f),
                primary ? Accent : UiPalette.ButtonLine);
            var hover = image.gameObject.AddComponent<UiHover>();
            hover.Setup(text, line, primary ? Ink : Muted, Ink, rest, lineHover);
            return button;
        }

        /// <summary>Pasek postępu: cienkie tło + wypełnienie (skalowane w poziomie).</summary>
        public static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            var back = Panel(parent, name, anchor, position, size, Faint);
            var fillRect = Rect(back.transform, "Fill", new Vector2(0f, 0.5f), Vector2.zero, size);
            fillRect.pivot = new Vector2(0f, 0.5f);
            var image = fillRect.gameObject.AddComponent<Image>();
            image.color = fill;
            image.raycastTarget = false;
            return fillRect;
        }

        /// <summary>Cienki okrąg (przełącznik wyłączony) — Resources/UI/Ring (Tools → To The Stars → Bake UI Sprites).</summary>
        public static Sprite RingSprite => Resources.Load<Sprite>("UI/Ring");
        /// <summary>Pełna kropka (przełącznik włączony) — Resources/UI/Dot.</summary>
        public static Sprite DotSprite => Resources.Load<Sprite>("UI/Dot");

        /// <summary>Grubość linii pasków w stylu gry (postęp, teleport, suwak głośności) [j. UI].</summary>
        public const float LineHeight = 2f;

        /// <summary>
        /// Suwak w stylu pasków z HUD (postęp, teleport): cienka linia — tło biel 16%, wypełnienie turkusem do wartości —
        /// i cienki pionowy biały wskaźnik w miejscu wartości. Klikanie i przeciąganie na całej wysokości. Zakres 0–1.
        /// </summary>
        public static UnityEngine.UI.Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 position, float width)
        {
            const float indicatorWidth = 2f, indicatorHeight = 8f; // niski, subtelny wskaźnik
            var hit = Panel(parent, name, anchor, position, new Vector2(width, 28f), Color.clear);
            hit.raycastTarget = true; // cała wysokość łapie kliknięcia, nie tylko cienka linia
            var root = hit.rectTransform;

            Panel(root, "Rail", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, LineHeight), Faint);

            var fillArea = Rect(root, "Fill Area", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, LineHeight));
            var fill = Panel(fillArea, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = Rect(root, "Handle Slide Area", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, indicatorHeight));
            var indicator = Panel(handleArea, "Indicator", new Vector2(0f, 0.5f), Vector2.zero,
                new Vector2(indicatorWidth, indicatorHeight), Ink);

            var slider = hit.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = indicator.rectTransform;
            slider.targetGraphic = indicator;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            // Slider rozciąga uchwyt na całą wysokość obszaru (anchor y 0–1) — sizeDelta.y dodawałby się drugi raz (16 zamiast 8)
            indicator.rectTransform.sizeDelta = new Vector2(indicatorWidth, 0f);
            return slider;
        }

        /// <summary>
        /// Przełącznik: cienki biały okrąg (wyłączony), włączony płynnie wypełnia się turkusową kropką (<see cref="UiSwitch"/>).
        /// Zwraca <see cref="Toggle"/>.
        /// </summary>
        public static Toggle Switch(Transform parent, string name, Vector2 anchor, Vector2 position)
        {
            const float size = 20f;
            var hit = Panel(parent, name, anchor, position, new Vector2(size + 8f, size + 8f), Color.clear);
            hit.raycastTarget = true;
            var ring = Panel(hit.transform, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), Ink);
            ring.sprite = RingSprite;
            var dot = Panel(hit.transform, "Dot", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), Accent);
            dot.sprite = DotSprite;

            var toggle = hit.gameObject.AddComponent<Toggle>();
            toggle.transition = Selectable.Transition.None;
            toggle.targetGraphic = hit;
            toggle.graphic = null; // stan pokazuje kropka (UiSwitch, płynnie)
            hit.gameObject.AddComponent<UiSwitch>().Setup(ring, dot, Ink, Accent);
            return toggle;
        }

        /// <summary>Kwadratowa ramka z cienkich linii (np. pole przełącznika).</summary>
        public static Image Frame(Transform parent, string name, Vector2 anchor, Vector2 position, float size, Color line)
        {
            var box = Panel(parent, name, anchor, position, new Vector2(size, size), new Color(1f, 1f, 1f, 0.04f));
            box.raycastTarget = true;
            var t = box.transform;
            Hairline(t, "Top", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(size, 1.5f), line);
            Hairline(t, "Bottom", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(size, 1.5f), line);
            Hairline(t, "Left", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1.5f, size), line);
            Hairline(t, "Right", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(1.5f, size), line);
            return box;
        }

        public static void SetFill(RectTransform fill, float value) =>
            fill.localScale = new Vector3(Mathf.Clamp01(value), 1f, 1f);

        public const string CanvasName = "UI";

        /// <summary>Wspólny Canvas gry (obiekt „UI” w scenie) — tworzony, jeśli go nie ma.</summary>
        public static Canvas SharedCanvas()
        {
            var existing = GameObject.Find(CanvasName);
            if (existing != null && existing.TryGetComponent(out Canvas c)) return c;
            return Canvas(null, CanvasName, 10);
        }

        /// <summary>Panel na cały ekran (rodzic sekcji interfejsu: ekran startowy, HUD, napisy).</summary>
        public static RectTransform FullScreen(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>EventSystem z modułem Input System (kliknięcia w przyciski) — tworzony, jeśli w scenie go nie ma.</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
