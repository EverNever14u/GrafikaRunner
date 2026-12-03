using TMPro;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Napisy końcowe (<see cref="CreditsRoll"/>): tytuł, autor i technologia wjeżdżają od dołu i odjeżdżają za górną krawędź,
    /// a jadące pod nimi „Dziękuję za grę!” z czasem ucieczki zatrzymuje się na środku ekranu; potem pojawia się podpowiedź
    /// o powrocie na start.
    /// Interfejs to zwykłe obiekty w scenie (UI → Credits): treść napisów edytujesz w TextMeshPro obiektu „Roll”, podziękowanie
    /// w „Thanks” (wysokości liczone automatycznie), czas wpisuje gra do „Thanks/Time”. Domyślny układ tworzy <see cref="BuildDefaultUi"/>.
    /// </summary>
    public class CreditsRoller : MonoBehaviour
    {
        [Header("Obiekty interfejsu (UI → Credits)")]
        [SerializeField] GameObject root;
        [Tooltip("Tekst napisów — kotwica i pivot na dole po środku (przesuwany w górę, odjeżdża za ekran).")]
        [SerializeField] TMP_Text rollText;
        [Tooltip("Podziękowanie — kotwica i pivot na dole po środku; zatrzymuje się na środku ekranu.")]
        [SerializeField] TMP_Text thanksText;
        [Tooltip("Czas ucieczki pod podziękowaniem (wpisywany przez grę).")]
        [SerializeField] TMP_Text timeText;
        [SerializeField] TMP_Text hint;
        [Tooltip("Odstęp między napisami a podziękowaniem [jednostki UI].")]
        [SerializeField, Min(0f)] float gap = 420f;

        CreditsRoll roll;
        float time;

        public const string DefaultRollText =
            "<size=96><cspace=0.3em>TO THE STARS</cspace></size>\n\n\n\n" +
            Caption + "AUTOR" + CaptionEnd + "\nKamil Lewandowski\n\n\n" +
            Caption + "STWORZONE W" + CaptionEnd + "\nUnity";

        const string Caption = "<size=16><cspace=0.4em><alpha=#8C>";
        const string CaptionEnd = "<alpha=#FF></cspace></size>";
        const string DefaultThanks = "Dziękuję za grę!";

        public bool HasUi => root != null;
        public bool IsRunning { get; private set; }
        public bool IsFinished => IsRunning && roll.IsFinished(time);
        public float Duration => roll.Duration;
        public string FullText => rollText != null ? rollText.text : "";
        public string ThanksText => thanksText != null ? thanksText.text : "";
        public string TimeText => timeText != null ? timeText.text : "";
        public float TimeAlpha => timeText != null ? timeText.alpha : 0f;
        public float HintAlpha => hint != null ? hint.alpha : 0f;
        /// <summary>Pojawiła się podpowiedź „Naciśnij dowolny klawisz” — od tej chwili klawisz wraca na start.</summary>
        public bool HintShown => IsRunning && roll.HintFade(time) > 0f;
        public float RollBottomY => rollText.rectTransform.anchoredPosition.y;
        public float ThanksCentreY => thanksText.rectTransform.anchoredPosition.y + 0.5f * thanksText.rectTransform.sizeDelta.y;

        /// <param name="note">Komunikat pod czasem (nowy rekord / przejazd z nieśmiertelnością) — pusty = brak.</param>
        public void Begin(float speed, float escapeTime, string note = "")
        {
            if (root == null) BuildDefaultUi(Ui.SharedCanvas().transform);
            root.SetActive(true);
            root.transform.SetAsLastSibling(); // nad resztą interfejsu
            if (timeText != null) timeText.text = GameTexts.YourTime(escapeTime) + (string.IsNullOrEmpty(note) ? "" : "\n" + note);

            float content = FitHeight(rollText);
            float finale = FitHeight(thanksText);

            // CanvasScaler dopasowany do wysokości: ekran ma zawsze ReferenceHeight jednostek UI
            roll = new CreditsRoll(content, finale, gap, Ui.ReferenceHeight, speed);
            time = 0f;
            IsRunning = true;
            Apply();
        }

        static float FitHeight(TMP_Text text)
        {
            text.ForceMeshUpdate();
            float height = text.preferredHeight;
            var rect = text.rectTransform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            return height;
        }

        void Update()
        {
            if (!IsRunning) return;
            time += Time.deltaTime;
            Apply();
        }

        void Apply()
        {
            rollText.rectTransform.anchoredPosition = new Vector2(0f, roll.RollBottomAt(time));
            if (thanksText != null) thanksText.rectTransform.anchoredPosition = new Vector2(0f, roll.FinaleBottomAt(time));
            // najpierw czas ucieczki (z komunikatem), a „Naciśnij dowolny klawisz” chwilę później (CreditsRoll.HintDelay)
            float fade = roll.EndFade(time);
            if (timeText != null) timeText.alpha = fade;
            if (hint != null) hint.alpha = roll.HintFade(time) * (0.6f + 0.4f * Mathf.Sin(time * 3f));
        }

        /// <summary>Tworzy domyślny układ napisów pod <paramref name="canvas"/> i podpina referencje.</summary>
        public void BuildDefaultUi(Transform canvas)
        {
            var bottom = new Vector2(0.5f, 0f);
            var rootRect = Ui.FullScreen(canvas, "Credits");
            root = rootRect.gameObject;

            rollText = Ui.Text(rootRect, "Roll", DefaultRollText, 40f, bottom, Vector2.zero, new Vector2(1600f, 100f),
                TextAlignmentOptions.Bottom);
            rollText.lineSpacing = 12f;

            hint = Ui.Label(rootRect, "Hint", "Naciśnij dowolny klawisz, aby wrócić na start", 14f, bottom, new Vector2(0f, 90f),
                new Vector2(1600f, 30f));
            hint.alpha = 0f;

            AddMissingUi();
            root.SetActive(false);
        }

        /// <summary>
        /// Dokłada do istniejących napisów w scenie elementy z nowszej wersji: podziękowanie z czasem (zatrzymuje się na środku)
        /// — tylko brakujące, istniejących obiektów ani ich treści nie rusza (zasada §4.1). Używane wyłącznie w edytorze przez
        /// Tools → To The Stars → Create Game UI i przez <see cref="BuildDefaultUi"/> (testy) — nigdy w trakcie gry.
        /// </summary>
        public void AddMissingUi()
        {
            if (root == null || rollText == null) return;

            if (thanksText == null)
            {
                var bottom = new Vector2(0.5f, 0f);
                thanksText = Ui.Text(root.transform, "Thanks", DefaultThanks, 56f, bottom, new Vector2(0f, -2000f),
                    new Vector2(1600f, 80f), TextAlignmentOptions.Bottom);
                if (hint != null) thanksText.transform.SetSiblingIndex(hint.transform.GetSiblingIndex());
            }

            if (timeText == null)
            {
                timeText = Ui.Label(thanksText.transform, "Time", GameTexts.YourTime(0f), 18f, new Vector2(0.5f, 0f),
                    new Vector2(0f, -28f), new Vector2(1600f, 30f));
                timeText.rectTransform.pivot = new Vector2(0.5f, 1f);
                timeText.alpha = 0f; // pokazywany razem z podpowiedzią na końcu napisów
            }
        }
    }
}
