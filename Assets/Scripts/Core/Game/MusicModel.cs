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

        /// <summary>
        /// Który utwór gry gra w danej chwili jazdy i od którego miejsca: utwory po kolei (drugi zaczyna się, gdy skończy się
        /// pierwszy), po ostatnim cisza (−1). Puste miejsca (długość 0) są pomijane.
        /// </summary>
        public static (int index, float time) RunPlaylistAt(float runTime, float[] lengths)
        {
            float start = 0f;
            for (int i = 0; lengths != null && i < lengths.Length; i++)
            {
                if (lengths[i] <= 0f) continue;
                if (runTime < start + lengths[i]) return (i, Math.Max(0f, runTime - start));
                start += lengths[i];
            }
            return (-1, 0f);
        }

        /// <summary>
        /// Czy utwór trzymać równo z czasem jazdy: tylko w trakcie jazdy. Po starcie z rampy statek jest zamrożony (czas jazdy
        /// stoi) — wtedy muzyka gra swobodnie, a kolejny utwór zaczyna się, gdy poprzedni się skończy.
        /// </summary>
        public static bool FollowsRunClock(GameState state) => state == GameState.Playing;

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
