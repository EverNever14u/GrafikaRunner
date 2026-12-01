namespace ToTheStars.Core.Player
{
    /// <summary>
    /// Wejście gracza w jednym kroku symulacji (niezależne od systemu wejścia Unity).
    /// <see cref="Horizontal"/> to oś ciągła; <see cref="DivePressed"/> i <see cref="Dash"/> to zdarzenia jednorazowe
    /// (kliknięcia) — model stosuje je raz na wywołanie <see cref="PlayerMotionModel.Step"/>.
    /// </summary>
    public readonly struct PlayerInput
    {
        /// <summary>-1 = w lewo, +1 = w prawo.</summary>
        public readonly float Horizontal;

        /// <summary>Kliknięcie nurkowania (działa tylko w powietrzu, trwa do lądowania).</summary>
        public readonly bool DivePressed;

        /// <summary>Kliknięcie dasha: -1 = w lewo, +1 = w prawo, 0 = brak.</summary>
        public readonly int Dash;

        public PlayerInput(float horizontal, bool divePressed = false, int dash = 0)
        {
            Horizontal = horizontal;
            DivePressed = divePressed;
            Dash = dash < 0 ? -1 : dash > 0 ? 1 : 0;
        }

        /// <summary>To samo wejście bez zdarzeń jednorazowych (dla kolejnych podkroków).</summary>
        public PlayerInput WithoutEvents() => new PlayerInput(Horizontal);
    }

    /// <summary>
    /// Bufor kliknięć między Update (wykrywanie naciśnięć co klatkę) a FixedUpdate (krok symulacji).
    /// Kliknięcie zostaje zapamiętane do najbliższego odczytu i oddane dokładnie raz — nie ginie, gdy w danej
    /// klatce nie było kroku fizyki, i nie powtarza się, gdy kroków było kilka.
    /// </summary>
    public class InputEventLatch
    {
        bool divePressed;
        int dash;

        public void PressDive() => divePressed = true;

        public void PressDash(int direction)
        {
            if (direction != 0) dash = direction < 0 ? -1 : 1;
        }

        public PlayerInput Consume(float horizontal)
        {
            var input = new PlayerInput(horizontal, divePressed, dash);
            divePressed = false;
            dash = 0;
            return input;
        }
    }
}
