using TMPro;
using ToTheStars.Core.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Napisy końcowe: tekst wjeżdża od dołu ekranu (<see cref="CreditsRoll"/>) i zatrzymuje się z „Thanks for playing” na środku,
    /// potem pojawia się podpowiedź o ponownej grze. Interfejs (Canvas + TextMeshPro) tworzony w locie — scena nie wymaga ustawiania UI.
    /// </summary>
    public class CreditsRoller : MonoBehaviour
    {
        const float ReferenceHeight = 1080f;

        [SerializeField] string title = "TO THE STARS";
        [TextArea(4, 12)]
        [SerializeField] string body = "A game by\n<b>[Your name]</b>\n\nMade with Unity 6 · URP";
        [SerializeField] string finalLine = "Thanks for playing";
        [SerializeField] string restartHint = "Press any key to fly again";
        [SerializeField] Color textColor = Color.white;

        Canvas canvas;
        RectTransform content;
        TextMeshProUGUI text;
        TextMeshProUGUI hint;
        CreditsRoll roll;
        float time;

        public bool IsRunning { get; private set; }
        public bool IsFinished => IsRunning && roll.IsFinished(time);
        public float Duration => roll.Duration;
        public string FullText => text != null ? text.text : ComposeText();
        public RectTransform Content => content;

        string ComposeText() =>
            $"<size=110><b>{title}</b></size>\n\n\n{body}\n\n\n\n<size=80>{finalLine}</size>";

        public void Begin(float speed)
        {
            if (canvas == null) BuildUi();
            canvas.gameObject.SetActive(true);
            text.text = ComposeText();
            text.ForceMeshUpdate();
            float height = text.preferredHeight;
            content.sizeDelta = new Vector2(content.sizeDelta.x, height);

            roll = new CreditsRoll(height, ReferenceHeight, speed);
            time = 0f;
            IsRunning = true;
            Apply();
        }

        void Update()
        {
            if (!IsRunning) return;
            time += Time.deltaTime;
            Apply();
        }

        void Apply()
        {
            content.anchoredPosition = new Vector2(0f, roll.BottomAt(time));
            float hintAlpha = IsFinished ? Mathf.Clamp01((time - roll.Duration) * 1.5f) * (0.6f + 0.4f * Mathf.Sin(time * 3f)) : 0f;
            hint.alpha = hintAlpha;
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("Credits", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, ReferenceHeight);
            scaler.matchWidthOrHeight = 1f; // wysokość ekranu w jednostkach UI zawsze = 1080

            var contentGo = new GameObject("Roll", typeof(RectTransform));
            content = contentGo.GetComponent<RectTransform>();
            content.SetParent(canvasGo.transform, false);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.sizeDelta = new Vector2(1600f, 100f);

            text = contentGo.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Bottom;
            text.fontSize = 46f;
            text.color = textColor;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;

            var hintGo = new GameObject("Hint", typeof(RectTransform));
            var hintRect = hintGo.GetComponent<RectTransform>();
            hintRect.SetParent(canvasGo.transform, false);
            hintRect.anchorMin = hintRect.anchorMax = new Vector2(0.5f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.anchoredPosition = new Vector2(0f, 90f);
            hintRect.sizeDelta = new Vector2(1600f, 60f);
            hint = hintGo.AddComponent<TextMeshProUGUI>();
            hint.text = restartHint;
            hint.alignment = TextAlignmentOptions.Center;
            hint.fontSize = 34f;
            hint.color = textColor;
            hint.alpha = 0f;
        }
    }
}
