using TMPro;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// HUD w trakcie jazdy: prędkość, pasek postępu do góry, naładowanie teleportu, nieśmiertelność (kod K).
    /// Interfejs to zwykłe obiekty w scenie (UI → Hud); domyślny układ tworzy <see cref="BuildDefaultUi"/>.
    /// Paski: obiekt „Fill” skalowany w poziomie (pivot po lewej).
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        [Header("Obiekty interfejsu (UI → Hud)")]
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text speedText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] RectTransform progressMarker;
        [SerializeField] RectTransform dashFill;
        [SerializeField] TMP_Text dashText;
        [SerializeField] TMP_Text cheatText;
        [Tooltip("Biały napis pod „Nieśmiertelność”: wynik nie liczy się do rekordu (zostaje po wyłączeniu kodu O).")]
        [SerializeField] TMP_Text recordNoteText;

        [Header("Kolor teleportu (gotowy)")]
        [SerializeField] Color dashReadyColor = new Color(0.58f, 0.93f, 1f);
        PlayerController player;
        float trackLength = 1f;

        public bool HasUi => root != null;
        public bool IsVisible => root != null && root.activeSelf;
        public string SpeedText => speedText != null ? speedText.text : "";
        public string DashText => dashText != null ? dashText.text : "";
        public float ProgressValue => progressFill != null ? progressFill.localScale.x : 0f;
        public bool CheatVisible => cheatText != null && cheatText.gameObject.activeSelf;
        public string CheatText => cheatText != null ? cheatText.text : "";
        public float CheatY => cheatText != null ? cheatText.rectTransform.anchoredPosition.y : 0f;
        public bool RecordNoteVisible => recordNoteText != null && recordNoteText.gameObject.activeSelf;
        public string RecordNoteText => recordNoteText != null ? recordNoteText.text : "";
        public Color RecordNoteColor => recordNoteText != null ? recordNoteText.color : Color.clear;
        public float RecordNoteY => recordNoteText != null ? recordNoteText.rectTransform.anchoredPosition.y : 0f;

        /// <summary>Stan kodu O w tym przejeździe — HUD pokazuje, że wynik nie liczy się do rekordu (także po wyłączeniu).</summary>
        public RunAssist Assist { get; set; }

        public void Show(PlayerController target, float length)
        {
            player = target;
            trackLength = length;
            if (root == null) BuildDefaultUi(Ui.SharedCanvas().transform);
            root.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        void LateUpdate()
        {
            if (IsVisible) Refresh();
        }

        void Refresh()
        {
            if (player == null || !player.IsReady) return;
            var s = player.State;
            

            float progress = HudModel.Progress(s.Z, trackLength);
            Ui.SetFill(progressFill, progress);
            if (progressMarker != null)
            {
                var bar = (RectTransform)progressFill.parent;
                progressMarker.anchoredPosition = new Vector2(progress * bar.rect.width, 0f);
            }

            Ui.SetFill(dashFill, HudModel.DashCharge(s.DashCooldownLeft, player.DashCooldown));
            if (dashText != null) dashText.color = s.DashCooldownLeft <= 0f ? dashReadyColor : Ui.Muted;

            // „Nieśmiertelność” (turkus) — gdy włączona; pod nią biały napis, że wynik nie liczy się do rekordu — zostaje po
            // wyłączeniu. Dwa osobne napisy w stałych miejscach — nic nie przeskakuje.
            bool used = Assist != null ? Assist.Used : player.Invincible;
            if (cheatText != null) cheatText.gameObject.SetActive(player.Invincible);
            if (recordNoteText != null) recordNoteText.gameObject.SetActive(used);
        }

        /// <summary>
        /// Dokłada do istniejącego HUD w scenie biały napis „Wynik nie liczy się do rekordu” pod „Nieśmiertelność” — tylko jeśli
        /// go brakuje (Tools → To The Stars → Create Game UI).
        /// </summary>
        public void AddMissingUi()
        {
            if (root == null || recordNoteText != null) return;
            var anchor = new Vector2(0f, 1f);
            var position = new Vector2(Ui.Margin, -56f);
            if (cheatText != null) position = cheatText.rectTransform.anchoredPosition + new Vector2(0f, -26f);
            recordNoteText = Ui.Label(root.transform, "RecordNote", GameTexts.NotCountedNote, 14f, anchor, position,
                new Vector2(700f, 26f), TextAlignmentOptions.Left);
            recordNoteText.color = Ui.Ink;
            recordNoteText.textWrappingMode = TextWrappingModes.NoWrap;
            recordNoteText.gameObject.SetActive(false);
        }

        /// <summary>Tworzy domyślny układ HUD pod <paramref name="canvas"/> i podpina referencje.</summary>
        public void BuildDefaultUi(Transform canvas)
        {
            const float m = Ui.Margin;
            var topLeft = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var bottomRight = new Vector2(1f, 0f);

            var rootRect = Ui.FullScreen(canvas, "Hud");
            root = rootRect.gameObject;

            // postęp do góry: cienka linia u góry
            progressFill = Ui.Bar(rootRect, "Progress", top, new Vector2(0f, -40f), new Vector2(640f, 2f), Ui.Accent);

            // teleport: etykieta + cienki pasek w prawym dolnym rogu; etykieta zapala się, gdy teleport jest gotowy
            dashFill = Ui.Bar(rootRect, "Dash", bottomRight, new Vector2(-m, 64f), new Vector2(220f, 2f), dashReadyColor);
            dashText = Ui.Label(rootRect, "DashLabel", "Teleport", 14f, bottomRight, new Vector2(-m, 78f), new Vector2(300f, 26f),
                TextAlignmentOptions.Right);

            cheatText = Ui.Label(rootRect, "Cheat", "Nieśmiertelność", 14f, topLeft, new Vector2(m, -30f), new Vector2(600f, 26f),
                TextAlignmentOptions.Left);
            cheatText.color = Ui.Accent;
            cheatText.gameObject.SetActive(false);
            AddMissingUi();

            root.SetActive(false);
        }
    }
}
