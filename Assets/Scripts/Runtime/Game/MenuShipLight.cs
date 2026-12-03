using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Ciepłe światło na statek w menu (z góry, od strony kamery) — wydobywa jasny kadłub w nocy i odbija się w piasku. Po starcie gaśnie w czasie
    /// przejazdu kamery (<see cref="MenuKeyLight"/>), w trakcie gry jest wyłączone. Obiekt w scenie (dziecko PlayerShip) —
    /// pozycję, kolor, zasięg i kąt ustawia się w Inspectorze.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class MenuShipLight : MonoBehaviour
    {
        [SerializeField] FinaleDirector director;
        [SerializeField, Min(0f)] float fullIntensity = 32f;
        [SerializeField, Min(0f)] float fadeTime = 1.8f;

        Light lamp;
        float sinceStart;

        public void Configure(FinaleDirector flow, float fullIntensity, float fadeTime)
        {
            director = flow;
            this.fullIntensity = fullIntensity;
            this.fadeTime = fadeTime;
        }

        void Awake() => lamp = GetComponent<Light>();

        void LateUpdate()
        {
            if (director == null) director = FindFirstObjectByType<FinaleDirector>();
            bool inMenu = director == null || director.State == GameState.Menu;
            sinceStart = inMenu ? 0f : sinceStart + Time.unscaledDeltaTime;
            float intensity = MenuKeyLight.Intensity(fullIntensity, inMenu, sinceStart, fadeTime);
            lamp.intensity = intensity;
            lamp.enabled = intensity > 0f;
        }
    }
}
