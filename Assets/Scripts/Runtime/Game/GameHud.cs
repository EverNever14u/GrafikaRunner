using TMPro;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// HUD w trakcie jazdy: prędkość, pasek postępu do góry, naładowanie teleportu, nieśmiertelność (kod P).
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

        [Header("Kolory teleportu")]
        [SerializeField] Color dashReadyColor = new Color(0.45f, 0.95f, 1f);
        [SerializeField] Color dashChargingColor = new Color(1f, 0.45f, 0.4f);

        PlayerController player;
        float trackLength = 1f;

        public bool HasUi => root != null;
        public bool IsVisible => root != null && root.activeSelf;
        public string SpeedText => speedText != null ? speedText.text : "";
        public string DashText => dashText != null ? dashText.text : "";
        public float ProgressValue => progressFill != null ? progressFill.localScale.x : 0f;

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
            speedText.text = GameTexts.Speed(s.Speed);

            float progress = HudModel.Progress(s.Z, trackLength);
            Ui.SetFill(progressFill, progress);
            if (progressMarker != null)
            {
                var bar = (RectTransform)progressFill.parent;
                progressMarker.anchoredPosition = new Vector2(progress * bar.rect.width, 0f);
            }

            Ui.SetFill(dashFill, HudModel.DashCharge(s.DashCooldownLeft, player.DashCooldown));
            dashText.text = HudModel.DashLabel(s.DashCooldownLeft);
            dashText.color = s.DashCooldownLeft <= 0f ? dashReadyColor : dashChargingColor;

            if (cheatText != null) cheatText.gameObject.SetActive(player.Invincible);
        }

        /// <summary>Tworzy domyślny układ HUD pod <paramref name="canvas"/> i podpina referencje.</summary>
        public void BuildDefaultUi(Transform canvas)
        {
            const float progressWidth = 900f;
            var topLeft = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);

            var rootRect = Ui.FullScreen(canvas, "Hud");
            root = rootRect.gameObject;

            speedText = Ui.Text(rootRect, "Speed", "0 km/h", 54f, topLeft, new Vector2(40f, -30f), new Vector2(420f, 70f),
                TextAlignmentOptions.Left);
            speedText.fontStyle = FontStyles.Bold;
            Outline(speedText);

            Ui.Text(rootRect, "StartLabel", "Start", 26f, top, new Vector2(-progressWidth / 2f - 70f, -38f), new Vector2(120f, 40f));
            Ui.Text(rootRect, "MountainLabel", "Góra", 26f, top, new Vector2(progressWidth / 2f + 70f, -38f), new Vector2(120f, 40f));
            progressFill = Ui.Bar(rootRect, "Progress", top, new Vector2(0f, -40f), new Vector2(progressWidth, 18f), Ui.Accent);
            progressMarker = Ui.Rect(progressFill.parent, "Marker", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, 34f));
            progressMarker.pivot = new Vector2(0.5f, 0.5f);
            progressMarker.gameObject.AddComponent<Image>().color = Color.white;

            dashFill = Ui.Bar(rootRect, "Dash", bottom, new Vector2(0f, 50f), new Vector2(360f, 14f), dashReadyColor);
            dashText = Ui.Text(rootRect, "DashLabel", "Teleport gotowy", 30f, bottom, new Vector2(0f, 72f), new Vector2(500f, 44f));
            Outline(dashText);

            cheatText = Ui.Text(rootRect, "Cheat", "NIEŚMIERTELNOŚĆ (kod P)", 30f, topLeft, new Vector2(40f, -100f), new Vector2(600f, 44f),
                TextAlignmentOptions.Left);
            cheatText.color = new Color(1f, 0.85f, 0.2f);
            Outline(cheatText);
            cheatText.gameObject.SetActive(false);

            root.SetActive(false);
        }

        static void Outline(TMP_Text t)
        {
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(20, 15, 30, 255);
        }
    }
}
