using System;
using TMPro;
using ToTheStars.Core.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Ekran startowy: statek stoi na starcie, kamera za nim (bez ruchu). Tytuł, przycisk „UCIEKAJ!”, ostatni wynik, rekord,
    /// sterowanie i opcje (kod testowy P).
    /// Interfejs to zwykłe obiekty w scenie (UI → StartMenu) — wygląd i teksty ustawiasz w edytorze, a tu są tylko referencje.
    /// Domyślny układ tworzy Tools → To The Stars → Create Game UI (<see cref="BuildDefaultUi"/>).
    /// </summary>
    public class StartMenu : MonoBehaviour
    {
        [Header("Obiekty interfejsu (UI → StartMenu)")]
        [SerializeField] GameObject root;
        [SerializeField] GameObject mainPanel;
        [SerializeField] GameObject optionsPanel;
        [SerializeField] TMP_Text resultCaption;
        [SerializeField] TMP_Text resultText;
        [SerializeField] TMP_Text bestText;
        [SerializeField] Button startButton;
        [SerializeField] Button optionsButton;
        [SerializeField] Button backButton;
        [SerializeField] Toggle cheatToggle;
        [SerializeField] TMP_Text cheatLabel;

        [Header("Teksty opcji")]
        [SerializeField] string cheatOnText = "Kody testowe: P — nieśmiertelność + skok przed górę, O — sama nieśmiertelność";
        [SerializeField] string cheatOffText = "Kody testowe (P, O): wyłączone w tej wersji gry";

        GameOptions options;
        bool cheatAllowedByPreset = true;
        bool wired;

        public event Action StartPressed;
        public bool HasUi => root != null;
        public bool IsVisible => root != null && root.activeSelf;
        public string ResultText => resultText != null ? resultText.text : "";
        public bool OptionsOpen => optionsPanel != null && optionsPanel.activeSelf;
        public Toggle CheatToggle => cheatToggle;

        void Awake() => Wire();

        void Wire()
        {
            if (wired || root == null) return;
            wired = true;
            startButton.onClick.AddListener(PressStart);
            optionsButton.onClick.AddListener(OpenOptions);
            backButton.onClick.AddListener(CloseOptions);
            cheatToggle.onValueChanged.AddListener(v => { if (options != null) options.CheatEnabled = v; });
        }

        public void Show(ScoreKeeper scores, GameOptions gameOptions, bool cheatAllowed)
        {
            options = gameOptions;
            cheatAllowedByPreset = cheatAllowed;
            if (root == null) BuildDefaultUi(Ui.SharedCanvas().transform);
            Wire();
            Ui.EnsureEventSystem();
            root.SetActive(true);
            mainPanel.SetActive(true);
            optionsPanel.SetActive(false);

            var last = scores.LastResult;
            resultText.text = last.HasValue ? GameTexts.Result(last.Value, scores.LastWasRecord) : "";
            if (resultCaption != null) resultCaption.gameObject.SetActive(last.HasValue);
            var best = scores.BestTime;
            bestText.text = best.HasValue ? GameTexts.Time(best.Value) : "—";
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        /// <summary>Start przejazdu (przycisk lub Enter).</summary>
        public void PressStart()
        {
            if (!IsVisible || OptionsOpen) return;
            StartPressed?.Invoke();
        }

        public void OpenOptions()
        {
            mainPanel.SetActive(false);
            optionsPanel.SetActive(true);
            cheatToggle.SetIsOnWithoutNotify(options == null || options.CheatEnabled);
            cheatToggle.interactable = cheatAllowedByPreset;
            cheatLabel.text = cheatAllowedByPreset ? cheatOnText : cheatOffText;
        }

        public void CloseOptions()
        {
            optionsPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        /// <summary>Tworzy domyślny układ ekranu startowego pod <paramref name="canvas"/> i podpina referencje.</summary>
        public void BuildDefaultUi(Transform canvas)
        {
            const float m = Ui.Margin;
            var topLeft = new Vector2(0f, 1f);
            var right = new Vector2(1f, 0.5f);
            var bottomLeft = Vector2.zero;
            var center = new Vector2(0.5f, 0.5f);

            var rootRect = Ui.FullScreen(canvas, "StartMenu");
            root = rootRect.gameObject;

            mainPanel = Ui.FullScreen(rootRect, "Main").gameObject;
            var main = mainPanel.transform;

            // znak gry — mały, rozstrzelony, w rogu
            Ui.Label(main, "Wordmark", "To the Stars", 16f, topLeft, new Vector2(m, -56f), new Vector2(600f, 30f),
                TextAlignmentOptions.Left);

            // prawa kolumna: start, podpowiedź klawisza, opcje
            startButton = Ui.TextButton(main, "StartButton", "Ucieknij do gwiazd", 50f, UiWeight.Light, right, new Vector2(-m, 40f),
                new Vector2(900f, 90f), TextAlignmentOptions.Right, 320f);
            Ui.Label(main, "StartHint", "Enter", 14f, right, new Vector2(-m, -26f), new Vector2(300f, 26f), TextAlignmentOptions.Right);
            optionsButton = Ui.TextButton(main, "OptionsButton", "Opcje", 17f, UiWeight.Medium, right, new Vector2(-m, -118f),
                new Vector2(300f, 50f), TextAlignmentOptions.Right, 90f);

            // lewy dół: ostatni wynik i rekord (etykieta + wartość), z cienką linią z boku
            Ui.Hairline(main, "Rule", bottomLeft, new Vector2(m - 30f, 60f), new Vector2(1.5f, 162f), Ui.Faint);
            resultCaption = Ui.Label(main, "LastResultCaption", "Ostatni wynik", 14f, bottomLeft, new Vector2(m, 192f),
                new Vector2(900f, 26f), TextAlignmentOptions.Left);
            resultText = Ui.Text(main, "LastResult", "", 34f, bottomLeft, new Vector2(m, 146f), new Vector2(900f, 46f),
                TextAlignmentOptions.Left);
            Ui.Label(main, "BestCaption", "Rekord", 14f, bottomLeft, new Vector2(m, 106f), new Vector2(900f, 26f),
                TextAlignmentOptions.Left);
            bestText = Ui.Text(main, "Best", "—", 34f, bottomLeft, new Vector2(m, 60f), new Vector2(900f, 46f),
                TextAlignmentOptions.Left);
            resultText.textWrappingMode = bestText.textWrappingMode = TextWrappingModes.NoWrap;

            // opcje: przyciemnienie całego ekranu, treść na środku
            var scrim = Ui.Panel(rootRect, "OptionsPanel", center, Vector2.zero, Vector2.zero, Ui.Scrim);
            scrim.rectTransform.anchorMin = Vector2.zero;
            scrim.rectTransform.anchorMax = Vector2.one;
            scrim.rectTransform.sizeDelta = Vector2.zero;
            scrim.raycastTarget = true;
            optionsPanel = scrim.gameObject;
            var opt = optionsPanel.transform;

            var header = Ui.Text(opt, "Header", "Opcje", 60f, center, new Vector2(0f, 170f), new Vector2(1000f, 90f));
            header.fontStyle = FontStyles.UpperCase;
            header.characterSpacing = 16f;
            Ui.Hairline(opt, "HeaderLine", center, new Vector2(0f, 112f), new Vector2(56f, 2f), Ui.Accent);

            var box = Ui.Frame(opt, "CheatToggle", center, new Vector2(-520f, 0f), 26f, new Color(1f, 1f, 1f, 0.6f));
            var check = Ui.Panel(box.transform, "Checkmark", center, Vector2.zero, new Vector2(12f, 12f), Ui.Accent);
            cheatToggle = box.gameObject.AddComponent<Toggle>();
            cheatToggle.transition = Selectable.Transition.None;
            cheatToggle.targetGraphic = box;
            cheatToggle.graphic = check;
            cheatLabel = Ui.Text(opt, "CheatLabel", cheatOnText, 24f, center, new Vector2(24f, 0f), new Vector2(1032f, 80f),
                TextAlignmentOptions.Left);

            backButton = Ui.TextButton(opt, "BackButton", "Wróć", 17f, UiWeight.Medium, center, new Vector2(0f, -170f),
                new Vector2(300f, 50f), TextAlignmentOptions.Center, 90f);
            optionsPanel.SetActive(false);
            root.SetActive(false);
        }
    }
}
