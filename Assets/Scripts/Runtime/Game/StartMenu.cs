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
        [SerializeField] TMP_Text resultText;
        [SerializeField] TMP_Text bestText;
        [SerializeField] Button startButton;
        [SerializeField] Button optionsButton;
        [SerializeField] Button backButton;
        [SerializeField] Toggle cheatToggle;
        [SerializeField] TMP_Text cheatLabel;

        [Header("Teksty opcji")]
        [SerializeField] string cheatOnText = "Kod testowy (klawisz P): nieśmiertelność i przeniesienie przed górę końcową";
        [SerializeField] string cheatOffText = "Kod testowy (klawisz P): wyłączony w tej wersji gry";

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
            resultText.text = last.HasValue ? "Ostatni wynik: " + GameTexts.Result(last.Value, scores.LastWasRecord) : "";
            bestText.text = GameTexts.BestTime(scores.BestTime);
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
            var top = new Vector2(0.5f, 1f);
            var center = new Vector2(0.5f, 0.5f);
            var bottom = new Vector2(0.5f, 0f);

            var rootRect = Ui.FullScreen(canvas, "StartMenu");
            root = rootRect.gameObject;

            mainPanel = Ui.FullScreen(rootRect, "Main").gameObject;
            var main = mainPanel.transform;

            var title = Ui.Text(main, "Title", "TO THE STARS", 120f, top, new Vector2(0f, -60f), new Vector2(1600f, 160f));
            title.fontStyle = FontStyles.Bold;
            title.outlineWidth = 0.15f;
            title.outlineColor = new Color32(30, 20, 40, 255);

            resultText = Ui.Text(main, "LastResult", "", 40f, top, new Vector2(0f, -215f), new Vector2(1600f, 60f));
            bestText = Ui.Text(main, "Best", "Rekord: —", 32f, top, new Vector2(0f, -270f), new Vector2(1600f, 50f));
            foreach (var t in new[] { resultText, bestText })
            {
                t.outlineWidth = 0.2f;
                t.outlineColor = new Color32(20, 15, 30, 255);
            }

            startButton = Ui.Button(main, "StartButton", "UCIEKAJ!", 60f, top, new Vector2(-150f, -340f), new Vector2(420f, 110f), Ui.Accent);
            optionsButton = Ui.Button(main, "OptionsButton", "Opcje", 34f, top, new Vector2(170f, -360f), new Vector2(200f, 70f), Ui.PanelColor);

            Ui.Panel(main, "ControlsBack", bottom, new Vector2(0f, 40f), new Vector2(1500f, 70f), Ui.PanelColor);
            Ui.Text(main, "Controls",
                "A / D — skręt     Shift + A / D — teleport w bok     Shift — podgląd teleportu     Spacja — nurkowanie w locie",
                28f, bottom, new Vector2(0f, 40f), new Vector2(1460f, 70f));

            optionsPanel = Ui.Panel(rootRect, "OptionsPanel", center, Vector2.zero, new Vector2(1100f, 420f), Ui.PanelColor).gameObject;
            var opt = optionsPanel.transform;
            Ui.Text(opt, "Header", "Opcje", 56f, top, new Vector2(0f, -30f), new Vector2(1000f, 80f)).fontStyle = FontStyles.Bold;

            var toggleRect = Ui.Rect(opt, "CheatToggle", center, new Vector2(-430f, 10f), new Vector2(70f, 70f));
            var box = toggleRect.gameObject.AddComponent<Image>();
            box.color = new Color(1f, 1f, 1f, 0.15f);
            var check = Ui.Panel(toggleRect, "Checkmark", center, Vector2.zero, new Vector2(46f, 46f), Ui.Accent);
            cheatToggle = toggleRect.gameObject.AddComponent<Toggle>();
            cheatToggle.targetGraphic = box;
            cheatToggle.graphic = check;
            cheatLabel = Ui.Text(opt, "CheatLabel", cheatOnText, 32f, center, new Vector2(70f, 10f), new Vector2(860f, 100f),
                TextAlignmentOptions.Left);

            backButton = Ui.Button(opt, "BackButton", "Wróć", 34f, bottom, new Vector2(0f, 40f), new Vector2(260f, 70f), Ui.Accent);
            optionsPanel.SetActive(false);
            root.SetActive(false);
        }
    }
}
