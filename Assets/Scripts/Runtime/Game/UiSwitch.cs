using UnityEngine;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Wygląd przełącznika (<see cref="Ui.Switch"/>): wyłączony — cienki biały okrąg; włączony — okrąg płynnie wypełnia się
    /// turkusową kropką (kropka rośnie od środka, okrąg przechodzi w turkus). Sama logika — w <see cref="Toggle"/>.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class UiSwitch : MonoBehaviour
    {
        [SerializeField] Graphic ring;
        [SerializeField] Graphic dot;
        [SerializeField] Color ringColor = new Color(0.97f, 0.96f, 0.94f, 0.75f);
        [SerializeField] Color onColor = new Color(0.5f, 0.9f, 0.95f);
        [SerializeField] float speed = 9f;

        Toggle toggle;
        float fill; // 0 — okrąg, 1 — kropka

        /// <summary>Wypełnienie kropką 0–1.</summary>
        public float DotFill => fill;
        public bool UsesCircles => ring is Image r && r.sprite != null && dot is Image d && d.sprite != null;

        public void Setup(Graphic ring, Graphic dot, Color ringColor, Color onColor)
        {
            this.ring = ring;
            this.dot = dot;
            this.ringColor = new Color(ringColor.r, ringColor.g, ringColor.b, 0.75f);
            this.onColor = onColor;
            Snap();
        }

        void Awake() => Snap();

        /// <summary>Ustawia od razu bieżący stan (bez animacji) — np. przy otwieraniu opcji.</summary>
        public void Snap()
        {
            toggle = GetComponent<Toggle>();
            fill = toggle.isOn ? 1f : 0f;
            Apply();
        }

        void Update()
        {
            float target = toggle.isOn ? 1f : 0f;
            if (Mathf.Approximately(fill, target)) return;
            fill = Mathf.MoveTowards(fill, target, speed * Time.unscaledDeltaTime);
            Apply();
        }

        void Apply()
        {
            float t = Mathf.SmoothStep(0f, 1f, fill);
            if (ring != null) ring.color = Color.Lerp(ringColor, onColor, t);
            if (dot != null)
            {
                dot.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, t);
                var c = onColor;
                c.a = t;
                dot.color = c;
            }
        }
    }
}
