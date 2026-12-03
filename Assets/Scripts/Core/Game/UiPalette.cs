using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Kolory i proporcje UI. Jeden akcent — turkus dysz statku (ten sam odcień co <see cref="ModelPalette.ShipEngine"/>),
    /// reszta to kość słoniowa w różnej przezroczystości. Przyciski bez kolorowych pasków: w spoczynku sam tekst, po najechaniu
    /// cienka neutralna linia; tylko główny przycisk ma mały turkusowy znacznik.
    /// </summary>
    public static class UiPalette
    {
        public static readonly Color Ink = new Color(0.97f, 0.96f, 0.94f, 1f);
        public static readonly Color Muted = new Color(0.97f, 0.96f, 0.94f, 0.55f);

        /// <summary>Turkus dysz — spokojniejszy i jaśniejszy niż emisja, czytelny na nocnym niebie.</summary>
        public static readonly Color Accent = EngineTurquoise();

        /// <summary>Linia pod przyciskiem po najechaniu — neutralna kość słoniowa.</summary>
        public static readonly Color ButtonLine = new Color(0.97f, 0.96f, 0.94f, 0.85f);

        /// <summary>Szerokość linii w spoczynku (przyciski drugorzędne) — brak linii.</summary>
        public const float ButtonLineRest = 0f;

        /// <summary>Znacznik głównego przycisku w spoczynku.</summary>
        public const float PrimaryMarkerWidth = 20f;

        static Color EngineTurquoise()
        {
            Color.RGBToHSV(ModelPalette.ShipEngine.Emission, out float h, out _, out _);
            return Color.HSVToRGB(h, 0.5f, 0.95f);
        }
    }
}
