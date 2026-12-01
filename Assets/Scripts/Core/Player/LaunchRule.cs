namespace ToTheStars.Core.Player
{
    /// <summary>
    /// Kiedy gracz odrywa się od ziemi?
    /// Żeby jechać po terenie, prędkość pionowa musi się zmienić z vyBefore na vyAfter (wymuszone przez zbocze).
    /// Jeśli wymagane przyspieszenie w dół jest większe niż grawitacja, ziemia „ucieka” spod gracza → lot.
    /// Działa zarówno dla gładkich grzbietów wydm, jak i dla ostrego końca rampy.
    /// </summary>
    public static class LaunchRule
    {
        public static float RequiredVerticalAcceleration(float verticalSpeedBefore, float verticalSpeedAfter, float dt)
            => (verticalSpeedAfter - verticalSpeedBefore) / dt;

        public static bool ShouldLaunch(float requiredVerticalAcceleration, float gravity)
            => requiredVerticalAcceleration < -gravity;
    }
}
