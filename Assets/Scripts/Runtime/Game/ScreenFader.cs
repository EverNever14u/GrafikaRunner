using System;
using ToTheStars.Core.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Czarna zasłona na cały ekran do płynnych przejść: po rozbiciu (i po napisach) ekran ściemnia się, za czernią
    /// wczytuje się scena, a ekran startowy rozjaśnia się z czerni (<see cref="FadeInOnNextLoad"/> przechodzi przez
    /// wczytanie sceny). Zasłona to zwykły obiekt w scenie (UI → ScreenFade, ostatni = na wierzchu), dokładany przez
    /// Tools → To The Stars → Create Game UI. Czas liczony bez skali czasu.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        /// <summary>Następna wczytana scena zaczyna się od czerni i rozjaśnia (ustawiane tuż przed przeładowaniem).</summary>
        public static bool FadeInOnNextLoad;

        [SerializeField] Image overlay;
        [Tooltip("Ściemnianie przed wczytaniem sceny [s].")]
        [SerializeField, Min(0f)] float fadeOutTime = 0.9f;
        [Tooltip("Rozjaśnianie ekranu startowego po wczytaniu [s].")]
        [SerializeField, Min(0f)] float fadeInTime = 1.3f;

        const float MaxStep = 1f / 30f;

        ScreenFadeModel model = new ScreenFadeModel(0f);
        Action whenBlack;

        public bool HasUi => overlay != null;
        public float Alpha => model.Alpha;
        /// <summary>Zasłona łapie kliknięcia (w trakcie przejścia), żeby nic nie dało się nacisnąć „przez czerń”.</summary>
        public bool BlocksInput => overlay != null && overlay.raycastTarget;
        /// <summary>Trwa ściemnianie albo ekran już jest czarny — powrót do menu w toku.</summary>
        public bool IsFadingOut => model.Target >= 1f && (model.IsFading || whenBlack != null || model.Alpha >= 1f);

        void Awake()
        {
            // w Awake, przed pierwszą klatką — bez mignięcia ekranu startowego przed czernią
            if (FadeInOnNextLoad)
            {
                FadeInOnNextLoad = false;
                model = new ScreenFadeModel(1f);
                model.Begin(0f, fadeInTime);
            }
            Apply();
        }

        void Start()
        {
            if (overlay == null) BuildDefaultUi(Ui.SharedCanvas().transform); // scena bez zasłony (np. testy)
            Apply();
        }

        /// <summary>Ściemnia ekran i po dojściu do czerni wywołuje <paramref name="then"/> (np. wczytanie sceny). Raz.</summary>
        public void FadeOutThen(Action then)
        {
            if (IsFadingOut) return;
            whenBlack = then;
            model.Begin(1f, fadeOutTime);
            Apply();
        }

        void Update()
        {
            // krok ograniczony: pierwsza klatka po wczytaniu sceny trwa długo (teren) — bez tego przejście przeskoczyłoby od razu
            model.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxStep));
            Apply();
            if (whenBlack != null && !model.IsFading && model.Alpha >= 1f)
            {
                var action = whenBlack;
                whenBlack = null;
                action();
            }
        }

        void Apply()
        {
            if (overlay == null) return;
            float a = model.Alpha;
            var c = overlay.color;
            overlay.color = new Color(c.r, c.g, c.b, a);
            overlay.enabled = a > 0f;
            overlay.raycastTarget = a > 0f;
        }

        /// <summary>Czarna zasłona na cały ekran, na wierzchu interfejsu. Używane przez Create Game UI (i awaryjnie bez sceny).</summary>
        public void BuildDefaultUi(Transform canvas)
        {
            var rect = Ui.FullScreen(canvas, "ScreenFade");
            rect.SetAsLastSibling(); // rysowane ostatnie = nad HUD, menu i napisami
            overlay = rect.gameObject.AddComponent<Image>();
            overlay.color = new Color(0f, 0f, 0f, 0f);
            overlay.enabled = false;
            overlay.raycastTarget = false;
        }
    }
}
