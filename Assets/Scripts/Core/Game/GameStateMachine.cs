using System;

namespace ToTheStars.Core.Game
{
    public enum GameState
    {
        /// <summary>Ekran startowy (statek czeka na starcie).</summary>
        Menu,
        /// <summary>Jazda.</summary>
        Playing,
        /// <summary>Start ze szczytu góry w gwiazdy.</summary>
        Launching,
        /// <summary>Napisy końcowe.</summary>
        Credits,
        /// <summary>Napisy dojechały — czekamy na klawisz (nowa trasa).</summary>
        Finished,
        /// <summary>Zderzenie z przeszkodą.</summary>
        Crashed
    }

    /// <summary>
    /// Przebieg gry: (Menu →) Playing → Launching → Credits → Finished, albo Playing → Crashed.
    /// Dojechanie do szczytu góry to zawsze wygrana; w trakcie finału nic nie może rozbić statku.
    /// </summary>
    public class GameStateMachine
    {
        readonly FinaleSettings settings;
        float creditsDuration = 20f;

        public GameState State { get; private set; }
        public float TimeInState { get; private set; }
        /// <summary>Czas od startu w gwiazdy (rośnie dalej podczas napisów).</summary>
        public float TimeSinceLaunch { get; private set; }

        public event Action<GameState> Changed;

        public GameStateMachine(FinaleSettings settings, bool startInMenu = false)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            State = startInMenu ? GameState.Menu : GameState.Playing;
        }

        /// <summary>Czas przewijania napisów (zależy od ich wysokości na ekranie).</summary>
        public void SetCreditsDuration(float seconds) => creditsDuration = Math.Max(0f, seconds);

        /// <summary>Start przejazdu z ekranu startowego.</summary>
        public bool StartRun()
        {
            if (State != GameState.Menu) return false;
            Enter(GameState.Playing, 0f);
            return true;
        }

        public bool ReachFinish()
        {
            if (State != GameState.Playing) return false;
            TimeSinceLaunch = 0f;
            Enter(GameState.Launching, 0f);
            return true;
        }

        public bool Crash()
        {
            if (State != GameState.Playing) return false;
            Enter(GameState.Crashed, 0f);
            return true;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || State == GameState.Menu || State == GameState.Playing || State == GameState.Crashed) return;
            TimeInState += dt;
            if (State != GameState.Finished) TimeSinceLaunch += dt;

            if (State == GameState.Launching && TimeInState >= settings.creditsDelay)
                Enter(GameState.Credits, TimeInState - settings.creditsDelay);
            if (State == GameState.Credits && TimeInState >= creditsDuration)
                Enter(GameState.Finished, TimeInState - creditsDuration);
        }

        void Enter(GameState state, float leftover)
        {
            State = state;
            TimeInState = leftover;
            Changed?.Invoke(state);
        }
    }
}
