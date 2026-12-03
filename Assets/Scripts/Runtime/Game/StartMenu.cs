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

        [Header("Jak grać (UI → StartMenu → HelpPanel)")]
        [SerializeField] Button helpButton;
        [SerializeField] GameObject helpPanel;
        [SerializeField] Button helpBackButton;
        [SerializeField] TMP_Text helpGoalText;
        [SerializeField] TMP_Text helpKeysText; // sterowanie: klawisze + czynności

        [Header("Opcje: czyszczenie rekordu")]
        [SerializeField] Button resetRecordsButton;
        [SerializeField] string resetRecordsText = "Wyczyść rekord";
        [SerializeField] string resetRecordsConfirmText = "Na pewno? Kliknij ponownie";
        [SerializeField] string resetRecordsDoneText = "Rekord wyczyszczony";

        [Header("Wyjście z gry")]
        [SerializeField] Button exitButton;

        [Header("Teksty opcji")]
        [SerializeField] string cheatOnText = "Kod testowy: O — włącz / wyłącz nieśmiertelność (przejazd nie liczy się do rekordu)";
        [SerializeField] string cheatOffText = "Kod testowy (O): wyłączony w tej wersji gry";

        GameOptions options;
        ScoreKeeper scores;
        bool cheatAllowedByPreset = true;
        bool wired;

        public event Action StartPressed;
        /// <summary>Przycisk „Wyjdź” — co dalej (zamknięcie gry), decyduje <see cref="FinaleDirector"/>.</summary>
        public event Action ExitPressed;
        public bool HasExitButton => exitButton != null;
        public bool HasUi => root != null;
        public bool IsVisible => root != null && root.activeSelf;
        public string ResultText => resultText != null ? resultText.text : "";
        public string BestText => bestText != null ? bestText.text : "";
        public bool HasResetRecordsButton => resetRecordsButton != null;
        /// <summary>Kliknięto „Wyczyść rekord” raz — czeka na potwierdzenie (drugie kliknięcie). Zamknięcie opcji anuluje.</summary>
        public bool ResetRecordsConfirmPending { get; private set; }
        public string HelpGoalText => helpGoalText != null ? helpGoalText.text : "";
        /// <summary>Odstęp w poziomie między kolumną celu a kolumną sterowania w panelu „Jak grać” [jednostki UI].</summary>
        public float HelpColumnsGap => helpGoalText != null && helpKeysText != null
            ? Left(helpKeysText.rectTransform) - Right(helpGoalText.rectTransform) : 0f;

        static float Left(RectTransform r) => r.anchoredPosition.x - r.pivot.x * r.rect.width;
        static float Right(RectTransform r) => r.anchoredPosition.x + (1f - r.pivot.x) * r.rect.width;
        public bool OptionsOpen => optionsPanel != null && optionsPanel.activeSelf;
        public Toggle CheatToggle => cheatToggle;
        public bool HasHelpUi => helpPanel != null;
        public bool HelpOpen => helpPanel != null && helpPanel.activeSelf;
        /// <summary>Cała treść panelu „Jak grać” (cel + sterowanie).</summary>
        public string HelpText =>
            string.Join("\n", helpGoalText != null ? helpGoalText.text : "", helpKeysText != null ? helpKeysText.text : "");

        void Awake() => Wire();

        void Wire()
        {
            if (wired || root == null) return;
            wired = true;
            startButton.onClick.AddListener(PressStart);
            optionsButton.onClick.AddListener(OpenOptions);
            backButton.onClick.AddListener(CloseOptions);
            cheatToggle.onValueChanged.AddListener(v => { if (options != null) options.CheatEnabled = v; });
            if (helpButton != null) helpButton.onClick.AddListener(OpenHelp);
            if (helpBackButton != null) helpBackButton.onClick.AddListener(CloseHelp);
            if (exitButton != null) exitButton.onClick.AddListener(PressExit);
            if (resetRecordsButton != null) resetRecordsButton.onClick.AddListener(PressResetRecords);
        }

        public void Show(ScoreKeeper scores, GameOptions gameOptions, bool cheatAllowed)
        {
            options = gameOptions;
            this.scores = scores;
            cheatAllowedByPreset = cheatAllowed;
            if (root == null) BuildDefaultUi(Ui.SharedCanvas().transform);
            Wire();
            Ui.EnsureEventSystem();
            root.SetActive(true);
            mainPanel.SetActive(true);
            optionsPanel.SetActive(false);
            if (helpPanel != null) helpPanel.SetActive(false);

            var last = scores.LastResult;
            resultText.text = last.HasValue ? GameTexts.Result(last.Value, scores.LastWasRecord, scores.LastWasAssisted) : "";
            if (resultCaption != null) resultCaption.gameObject.SetActive(last.HasValue);
            // rekord: czas ucieczki, a dopóki nie ma żadnej ucieczki — najdalej przejechany % trasy
            bestText.text = GameTexts.Best(scores.BestTime, scores.BestProgress);
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        /// <summary>Start przejazdu (przycisk lub Enter).</summary>
        public void PressStart()
        {
            if (!IsVisible || OptionsOpen || HelpOpen) return;
            StartPressed?.Invoke();
        }

        /// <summary>Wyjście z gry (tylko z głównego ekranu — nie z otwartych opcji / sterowania).</summary>
        public void PressExit()
        {
            if (!IsVisible || OptionsOpen || HelpOpen) return;
            ExitPressed?.Invoke();
        }

        public void OpenHelp()
        {
            if (helpPanel == null) return;
            mainPanel.SetActive(false);
            helpPanel.SetActive(true);
        }

        public void CloseHelp()
        {
            if (helpPanel != null) helpPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        public void OpenOptions()
        {
            mainPanel.SetActive(false);
            optionsPanel.SetActive(true);
            cheatToggle.SetIsOnWithoutNotify(options == null || options.CheatEnabled);
            cheatToggle.interactable = cheatAllowedByPreset;
            cheatLabel.text = cheatAllowedByPreset ? cheatOnText : cheatOffText;
            ResetRecordsConfirmPending = false;
            SetResetRecordsButton(resetRecordsText, interactable: true);
        }

        /// <summary>Opcje → „Wyczyść rekord”: kasuje najlepszy czas i najdalszy %, odświeża rekord na ekranie startowym.</summary>
        public void PressResetRecords()
        {
            if (scores == null || !OptionsOpen) return;
            // pierwsze kliknięcie tylko pyta — rekord kasuje dopiero drugie (potwierdzenie)
            if (!ResetRecordsConfirmPending)
            {
                ResetRecordsConfirmPending = true;
                SetResetRecordsButton(resetRecordsConfirmText, interactable: true);
                return;
            }
            ResetRecordsConfirmPending = false;
            scores.ResetRecords();
            bestText.text = GameTexts.Best(scores.BestTime, scores.BestProgress);
            SetResetRecordsButton(resetRecordsDoneText, interactable: false);
        }

        void SetResetRecordsButton(string text, bool interactable)
        {
            if (resetRecordsButton == null) return;
            resetRecordsButton.interactable = interactable;
            var label = resetRecordsButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = text;
        }

        public void CloseOptions()
        {
            ResetRecordsConfirmPending = false; // zamknięcie opcji anuluje potwierdzenie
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

            // prawa kolumna: start (główny), podpowiedź klawisza, a pod spodem drugorzędne: sterowanie, opcje
            startButton = Ui.TextButton(main, "StartButton", "Ucieknij do gwiazd", 50f, UiWeight.Light, right, new Vector2(-m, 40f),
                new Vector2(900f, 90f), TextAlignmentOptions.Right, 320f);
            Ui.Label(main, "StartHint", "Enter", 14f, right, new Vector2(-m, -26f), new Vector2(300f, 26f), TextAlignmentOptions.Right);
            optionsButton = Ui.TextButton(main, "OptionsButton", "Opcje", 17f, UiWeight.Medium, right, OptionsButtonPosition,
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

            AddMissingUi();
            root.SetActive(false);
        }

        /// <summary>
        /// Dokłada do istniejącego ekranu startowego elementy dodane w nowszych wersjach (panel „Jak grać”, przycisk „Wyjdź”)
        /// jako zwykłe obiekty w scenie — tylko brakujące, reszty nie rusza. Używane przez Tools → To The Stars → Create Game UI.
        /// </summary>
        public void AddMissingUi()
        {
            AddHelpUi();
            AddExitUi();
            AddResetRecordsUi();
        }

        /// <summary>Przycisk „Wyczyść rekord” w opcjach, pod przełącznikiem kodów testowych — tylko jeśli go brakuje.</summary>
        public void AddResetRecordsUi()
        {
            if (root == null || optionsPanel == null || resetRecordsButton != null) return;
            resetRecordsButton = Ui.TextButton(optionsPanel.transform, "ResetRecordsButton", resetRecordsText, 17f, UiWeight.Medium,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -85f), new Vector2(500f, 50f), TextAlignmentOptions.Center, 90f);
            if (wired) resetRecordsButton.onClick.AddListener(PressResetRecords); // UI dołożone już po podpięciu przycisków
        }

        /// <summary>Przycisk „Wyjdź” — ostatni w prawej kolumnie, pod „Opcje”.</summary>
        public void AddExitUi()
        {
            if (root == null || mainPanel == null || exitButton != null) return;
            exitButton = Ui.TextButton(mainPanel.transform, "ExitButton", "Wyjdź", 17f, UiWeight.Medium, new Vector2(1f, 0.5f),
                new Vector2(-Ui.Margin, -218f), new Vector2(300f, 50f), TextAlignmentOptions.Right, 90f);
            if (wired) exitButton.onClick.AddListener(PressExit); // UI dołożone już po podpięciu przycisków
        }

        static Vector2 OptionsButtonPosition => new Vector2(-Ui.Margin, -168f);

        /// <summary>Cel gry w panelu „Jak grać” — bardzo krótko.</summary>
        public const string DefaultGoal = "Doleć do góry na końcu pustyni i wystrzel w gwiazdy. Zderzenie kończy przejazd.";
        // kolumny panelu „Jak grać”: cel po lewej, sterowanie po prawej, z wyraźnym odstępem (~200 j.)
        const float GoalWidth = 500f;
        static Vector2 GoalColumn(float y) => new Vector2(-370f, y);
        static Vector2 ControlsColumn(float y) => new Vector2(380f, y);
        static readonly Vector2 OldOptionsButtonPosition = new Vector2(-Ui.Margin, -118f);

        /// <summary>
        /// Dokłada do istniejącego ekranu startowego przycisk „Sterowanie” i panel „Jak grać” (cel gry + klawisze) jako zwykłe
        /// obiekty w scenie — nic innego nie rusza (poza zrobieniem miejsca: „Opcje” zjeżdżają niżej, jeśli stoją w domyślnym
        /// miejscu). Używane przez <see cref="BuildDefaultUi"/> i Tools → To The Stars → Create Game UI.
        /// </summary>
        public void AddHelpUi()
        {
            if (root == null || mainPanel == null || helpPanel != null) return;
            const float m = Ui.Margin;
            var right = new Vector2(1f, 0.5f);
            var center = new Vector2(0.5f, 0.5f);
            var main = mainPanel.transform;

            if (optionsButton != null && optionsButton.transform is RectTransform optRect &&
                Vector2.Distance(optRect.anchoredPosition, OldOptionsButtonPosition) < 0.5f)
                optRect.anchoredPosition = OptionsButtonPosition;

            helpButton = Ui.TextButton(main, "HelpButton", "Sterowanie", 17f, UiWeight.Medium, right, new Vector2(-m, -118f),
                new Vector2(300f, 50f), TextAlignmentOptions.Right, 90f);

            // panel na całym ekranie, jak opcje
            var scrim = Ui.Panel(root.transform, "HelpPanel", center, Vector2.zero, Vector2.zero, Ui.Scrim);
            scrim.rectTransform.anchorMin = Vector2.zero;
            scrim.rectTransform.anchorMax = Vector2.one;
            scrim.rectTransform.sizeDelta = Vector2.zero;
            scrim.raycastTarget = true;
            helpPanel = scrim.gameObject;
            var help = helpPanel.transform;

            var header = Ui.Text(help, "Header", "Jak grać", 60f, center, new Vector2(0f, 300f), new Vector2(1200f, 90f));
            header.fontStyle = FontStyles.UpperCase;
            header.characterSpacing = 16f;
            Ui.Hairline(help, "HeaderLine", center, new Vector2(0f, 242f), new Vector2(56f, 2f), Ui.Accent);

            // lewa kolumna: cel gry
            Ui.Label(help, "GoalCaption", "Cel", 14f, center, GoalColumn(195f), new Vector2(GoalWidth, 26f), TextAlignmentOptions.Left);
            helpGoalText = Ui.Text(help, "Goal", DefaultGoal, 24f, center, GoalColumn(5f), new Vector2(GoalWidth, 280f),
                TextAlignmentOptions.TopLeft);
            helpGoalText.lineSpacing = 8f;

            // prawa kolumna: sterowanie — klawisze i czynności w dwóch kolumnach (ta sama liczba linii)
            Ui.Label(help, "ControlsCaption", "Sterowanie", 14f, center, ControlsColumn(195f), new Vector2(580f, 26f),
                TextAlignmentOptions.Left);
            // jeden tekst: klawisz (mały, rozstrzelony) + czynność od stałej pozycji (<pos>) — wiersze zawsze równo
            const string key = "<size=16><cspace=0.3em><alpha=#FF>";
            const string act = "</cspace></size><pos=230><alpha=#CC>";
            helpKeysText = Ui.Text(help, "Controls",
                key + "A / D  ·  ← →" + act + "skręt\n" +
                key + "SHIFT + A / D" + act + "teleport w bok\n" +
                key + "SHIFT" + act + "podgląd teleportu (trzymaj)\n" +
                key + "SPACJA" + act + "nurkowanie w locie\n" +
                key + "ENTER" + act + "start",
                22f, center, ControlsColumn(5f), new Vector2(580f, 280f), TextAlignmentOptions.TopLeft);
            helpKeysText.lineSpacing = 40f;

            helpBackButton = Ui.TextButton(help, "BackButton", "Wróć", 17f, UiWeight.Medium, center, new Vector2(0f, -300f),
                new Vector2(300f, 50f), TextAlignmentOptions.Center, 90f);
            helpPanel.SetActive(false);
            if (wired) // UI dołożone już po podpięciu przycisków
            {
                helpButton.onClick.AddListener(OpenHelp);
                helpBackButton.onClick.AddListener(CloseHelp);
            }
        }
    }
}
