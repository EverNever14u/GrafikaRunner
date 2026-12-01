using ToTheStars.Core.Player;

namespace ToTheStars.Runtime.Player
{
    /// <summary>Źródło wejścia — interfejs, by w testach podstawić sztuczne sterowanie.</summary>
    public interface IPlayerInputSource
    {
        PlayerInput Read();
    }
}
