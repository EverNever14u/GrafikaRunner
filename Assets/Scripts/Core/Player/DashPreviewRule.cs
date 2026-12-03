namespace ToTheStars.Core.Player
{
    /// <summary>
    /// Kiedy pokazywać hologramy podglądu teleportu: tylko w trakcie jazdy przy trzymanym Shift — nie na ekranie startowym
    /// (statek czeka), nie po zderzeniu ani w finale — i nie przez chwilę po teleporcie, gdy gracz wciąż trzyma Shift
    /// (inaczej hologramy „skaczą” razem ze statkiem).
    /// </summary>
    public static class DashPreviewRule
    {
        /// <summary>Jak długo po teleporcie hologramy są ukryte, mimo trzymanego Shift [s].</summary>
        public const float HideAfterDash = 0.2f;

        public static bool ShouldShow(bool previewHeld, bool ready, bool shipHeld, bool crashed, bool frozen, float timeSinceDash,
            float hideAfterDash) =>
            previewHeld && ready && !shipHeld && !crashed && !frozen && timeSinceDash >= hideAfterDash;

        /// <summary>Czas od ostatniego teleportu z odliczania ładowania dasha (brak ładowania = dawno).</summary>
        public static float TimeSinceDash(float cooldownLeft, float cooldown) =>
            cooldownLeft > 0f && cooldown > 0f ? cooldown - cooldownLeft : float.PositiveInfinity;
    }
}
