using System;

namespace ToTheStars.Core.Game
{
    public enum MusicTrack { None, Menu, Run }

    /// <summary>
    /// Logika muzyki: utwór menu na ekranie startowym, utwór gry od pierwszej chwili jazdy (czas utworu = czas jazdy, więc drop
    /// w muzyce trafia we wschód słońca — <see cref="VisualSettings.sunHorizonTime"/>), przez finał i napisy; po zderzeniu cisza.
    /// </summary>
    public static class MusicModel
    {
        /// <summary>Rozjazd czasu utworu i czasu jazdy, powyżej którego przestawiamy utwór [s].</summary>
        public const float ResyncTolerance = 0.15f;

        public static MusicTrack TrackFor(GameState state, float runTime)
        {
            switch (state)
            {
                case GameState.Menu: return MusicTrack.Menu;
                case GameState.Crashed: return MusicTrack.None;
                default: return runTime > 0f ? MusicTrack.Run : MusicTrack.None; // kamera jeszcze dojeżdża — cisza przed startem
            }
        }

        public static bool NeedsResync(float audioTime, float runTime, float clipLength) =>
            runTime < clipLength && Math.Abs(audioTime - runTime) > ResyncTolerance;

        /// <summary>Jeden krok wyciszania / pogłaśniania w stronę <paramref name="target"/> (pełna zmiana w <paramref name="fadeTime"/> s).</summary>
        public static float Fade(float current, float target, float dt, float fadeTime)
        {
            if (fadeTime <= 0f) return target;
            float step = dt / fadeTime;
            return current < target ? Math.Min(target, current + step) : Math.Max(target, current - step);
        }
    }
}
