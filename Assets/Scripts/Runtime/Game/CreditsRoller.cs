using TMPro;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Napisy końcowe: tekst wjeżdża od dołu ekranu (<see cref="CreditsRoll"/>) i zatrzymuje się z „Dziękujemy za grę!” na środku,
    /// potem pojawia się podpowiedź o powrocie na start.
    /// Interfejs to zwykłe obiekty w scenie (UI → Credits): treść napisów edytujesz w komponencie TextMeshPro obiektu „Roll”
    /// (wysokość liczona automatycznie). Domyślny układ tworzy <see cref="BuildDefaultUi"/>.
    /// </summary>
    public class CreditsRoller : MonoBehaviour
    {
        [Header("Obiekty interfejsu (UI → Credits)")]
        [SerializeField] GameObject root;
        [Tooltip("Tekst napisów — kotwica i pivot na dole po środku (przesuwany w górę).")]
        [SerializeField] TMP_Text rollText;
        [SerializeField] TMP_Text hint;

        CreditsRoll roll;
        float time;

        public bool HasUi => root != null;
        public bool IsRunning { get; private set; }
        public bool IsFinished => IsRunning && roll.IsFinished(time);
        public float Duration => roll.Duration;
        public string FullText => rollText != null ? rollText.text : "";

        RectTransform Content => rollText.rectTransform;

        public void Begin(float speed)
        {
            if (root == null) BuildDefaultUi(Ui.SharedCanvas().transform);
            root.SetActive(true);
            root.transform.SetAsLastSibling(); // nad resztą interfejsu
            rollText.ForceMeshUpdate();
            float height = rollText.preferredHeight;
            Content.sizeDelta = new Vector2(Content.sizeDelta.x, height);

            // CanvasScaler dopasowany do wysokości: ekran ma zawsze ReferenceHeight jednostek UI
            roll = new CreditsRoll(height, Ui.ReferenceHeight, speed);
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
            Content.anchoredPosition = new Vector2(0f, roll.BottomAt(time));
            if (hint != null)
                hint.alpha = IsFinished ? Mathf.Clamp01((time - roll.Duration) * 1.5f) * (0.6f + 0.4f * Mathf.Sin(time * 3f)) : 0f;
        }

        /// <summary>Tworzy domyślny układ napisów pod <paramref name="canvas"/> i podpina referencje.</summary>
        public void BuildDefaultUi(Transform canvas)
        {
            var bottom = new Vector2(0.5f, 0f);
            var rootRect = Ui.FullScreen(canvas, "Credits");
            root = rootRect.gameObject;

            const string caption = "<size=16><cspace=0.4em><alpha=#8C>";
            const string end = "<alpha=#FF></cspace></size>";
            rollText = Ui.Text(rootRect, "Roll",
                "<size=96><cspace=0.3em>TO THE STARS</cspace></size>\n\n\n\n" +
                caption + "AUTOR" + end + "\n[Twoje imię]\n\n\n" +
                caption + "STWORZONE W" + end + "\nUnity 6 · URP\n\n\n\n\n" +
                "<size=56>Dziękujemy za grę!</size>",
                40f, bottom, Vector2.zero, new Vector2(1600f, 100f), TextAlignmentOptions.Bottom);
            rollText.lineSpacing = 12f;

            hint = Ui.Label(rootRect, "Hint", "Naciśnij dowolny klawisz, aby wrócić na start", 14f, bottom, new Vector2(0f, 90f),
                new Vector2(1600f, 30f));
            hint.alpha = 0f;

            root.SetActive(false);
        }
    }
}
