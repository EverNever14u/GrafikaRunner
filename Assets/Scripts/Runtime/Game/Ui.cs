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
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>Pomocnik do budowania prostego interfejsu (uGUI + TextMeshPro) w kodzie — scena nie wymaga ręcznego ustawiania UI.</summary>
    public static class Ui
    {
        public const float ReferenceHeight = 1080f;
        public static readonly Color Accent = new Color(1f, 0.55f, 0.15f);
        public static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.1f, 0.78f);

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

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 position,
            Vector2 box, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rect = Rect(parent, name, anchor, position, box);
            var t = rect.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = alignment;
            t.color = Color.white;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Button Button(Transform parent, string name, string label, float fontSize, Vector2 anchor, Vector2 position,
            Vector2 size, Color color)
        {
            var image = Panel(parent, name, anchor, position, size, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            button.colors = colors;
            var text = Text(image.transform, "Label", label, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        /// <summary>Pasek postępu: tło + wypełnienie (skalowane w poziomie).</summary>
        public static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            var back = Panel(parent, name, anchor, position, size, new Color(0f, 0f, 0f, 0.45f));
            var fillRect = Rect(back.transform, "Fill", new Vector2(0f, 0.5f), Vector2.zero, size);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.gameObject.AddComponent<Image>().color = fill;
            return fillRect;
        }

        public static void SetFill(RectTransform fill, float value) =>
            fill.localScale = new Vector3(Mathf.Clamp01(value), 1f, 1f);

        /// <summary>EventSystem z modułem Input System (kliknięcia w przyciski) — tworzony, jeśli w scenie go nie ma.</summary>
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

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
