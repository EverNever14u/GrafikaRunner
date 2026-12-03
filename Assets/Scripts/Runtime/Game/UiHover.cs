using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Subtelna reakcja przycisku tekstowego: po najechaniu myszą lub zaznaczeniu tekst przechodzi w jaśniejszy kolor,
    /// a linia pod nim płynnie się wydłuża. Działa na czasie niezależnym od pauzy.
    /// </summary>
    public class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] Graphic label;
        [SerializeField] RectTransform line;
        [SerializeField] Color normalColor = Color.white;
        [SerializeField] Color hoverColor = Color.white;
        [SerializeField] float lineNormal = 40f;
        [SerializeField] float lineHover = 200f;
        [SerializeField, Min(0.1f)] float sharpness = 12f;

        [Tooltip("Przezroczystość napisu, gdy przycisk jest nieaktywny (np. „Wyczyść rekord” bez rekordu).")]
        [SerializeField, Range(0f, 1f)] float disabledAlpha = 0.3f;
        bool pointer, selected, lastInteractable = true;
        Selectable selectable;
        float t;

        bool Interactable => selectable == null || selectable.interactable;
        public bool IsHovered => Interactable && (pointer || selected);

        public void Setup(Graphic text, RectTransform underline, Color normal, Color hover, float lineWidth, float lineWidthHover)
        {
            label = text;
            line = underline;
            normalColor = normal;
            hoverColor = hover;
            lineNormal = lineWidth;
            lineHover = lineWidthHover;
            Apply();
        }

        void OnEnable()
        {
            pointer = selected = false;
            t = 0f;
            Apply();
        }

        void Update()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            float target = IsHovered ? 1f : 0f;
            if (Interactable != lastInteractable) { lastInteractable = Interactable; Apply(); } // wyszarzenie / powrót
            if (t == target) return;
            t = Mathf.Lerp(t, target, 1f - Mathf.Exp(-sharpness * Time.unscaledDeltaTime));
            if (Mathf.Abs(t - target) < 0.002f) t = target;
            Apply();
        }

        void Apply()
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            if (label != null)
            {
                var c = Color.Lerp(normalColor, hoverColor, e);
                if (!Interactable) c.a *= disabledAlpha; // nieaktywny — przygaszony, bez reakcji na najechanie
                label.color = c;
            }
            if (line != null) line.sizeDelta = new Vector2(Mathf.Lerp(lineNormal, lineHover, e), line.sizeDelta.y);
        }

        public void OnPointerEnter(PointerEventData eventData) => pointer = true;
        public void OnPointerExit(PointerEventData eventData) => pointer = false;
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) => selected = false;
    }
}
