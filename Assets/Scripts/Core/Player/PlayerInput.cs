namespace ToTheStars.Core.Player
{
    /// <summary>Wejście gracza w jednym kroku symulacji (niezależne od systemu wejścia Unity).</summary>
    public readonly struct PlayerInput
    {
        /// <summary>-1 = w lewo, +1 = w prawo.</summary>
        public readonly float Horizontal;

        /// <summary>Docisk: zwiększona grawitacja (przyspieszanie na zjazdach, szybsze lądowanie).</summary>
        public readonly bool Dive;

        public PlayerInput(float horizontal, bool dive)
        {
            Horizontal = horizontal;
            Dive = dive;
        }
    }
}
