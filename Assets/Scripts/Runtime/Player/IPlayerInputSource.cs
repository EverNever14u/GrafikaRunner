using ToTheStars.Core.Player;

namespace ToTheStars.Runtime.Player
{
    /// <summary>Źródło wejścia — interfejs, by w testach podstawić sztuczne sterowanie.</summary>
    public interface IPlayerInputSource
    {
        /// <summary>Wywoływane co klatkę (Update) — miejsce na wykrywanie kliknięć.</summary>
        void Poll() { }

        /// <summary>Wejście dla jednego kroku symulacji (FixedUpdate); zdarzenia jednorazowe są oddawane raz.</summary>
        PlayerInput Read();

        /// <summary>Podgląd dasha trzymany (Shift) — pokazuje hologramy miejsc, w których skończy się dash.</summary>
        bool DashPreviewHeld => false;
    }
}
