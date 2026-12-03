namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Wspomaganie w przejeździe (kody testowe): nieśmiertelność włączana / wyłączana klawiszem O (P włącza ją razem ze skokiem
    /// przed górę). Gdy choć raz była włączona, przejazd jest „wspomagany” i nie liczy się do rekordu (<see cref="ScoreKeeper"/>).
    /// </summary>
    public class RunAssist
    {
        public bool Invincible { get; private set; }

        /// <summary>Nieśmiertelność była włączona choć raz w tym przejeździe.</summary>
        public bool Used { get; private set; }

        /// <summary>O: włącza albo wyłącza nieśmiertelność; zwraca nowy stan.</summary>
        public bool ToggleInvincibility()
        {
            if (Invincible) Invincible = false;
            else EnableInvincibility();
            return Invincible;
        }

        public void EnableInvincibility()
        {
            Invincible = true;
            Used = true;
        }
    }
}
