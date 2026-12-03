using System;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Przewijanie napisów końcowych: napisy (tytuł, autor, technologia) wjeżdżają od dołu ze stałą prędkością i jadą dalej,
    /// aż znikną za górną krawędzią; pod nimi, po odstępie, jedzie podziękowanie („Dziękuję za grę!” + czas), które zatrzymuje się
    /// na środku ekranu. Współrzędne: dolna krawędź bloku względem dołu ekranu [px].
    /// </summary>
    public readonly struct CreditsRoll
    {
        public readonly float ContentHeight;
        public readonly float FinaleHeight;
        public readonly float Gap;
        public readonly float ViewHeight;
        public readonly float Speed;

        public CreditsRoll(float contentHeight, float finaleHeight, float gap, float viewHeight, float speed)
        {
            ContentHeight = Math.Max(0f, contentHeight);
            FinaleHeight = Math.Max(0f, finaleHeight);
            Gap = Math.Max(0f, gap);
            ViewHeight = Math.Max(0f, viewHeight);
            Speed = Math.Max(1e-3f, speed);
        }

        float Scrolled(float t) => Speed * Math.Max(0f, t);

        /// <summary>Dolna krawędź napisów — jadą bez zatrzymania (na starcie cały blok pod ekranem).</summary>
        public float RollBottomAt(float t) => -ContentHeight + Scrolled(t);

        /// <summary>Miejsce, w którym podziękowanie stoi: jego środek na środku ekranu.</summary>
        float FinaleRest => 0.5f * (ViewHeight - FinaleHeight);

        /// <summary>Dolna krawędź podziękowania — pod napisami, zatrzymuje się na środku ekranu.</summary>
        public float FinaleBottomAt(float t) => Math.Min(-ContentHeight - Gap - FinaleHeight + Scrolled(t), FinaleRest);

        /// <summary>Kiedy podziękowanie staje na środku [s].</summary>
        public float FinaleStopTime => (ContentHeight + Gap + FinaleHeight + FinaleRest) / Speed;

        /// <summary>Kiedy napisy całe znikną za górną krawędzią [s].</summary>
        public float RollGoneTime => (ContentHeight + ViewHeight) / Speed;

        /// <summary>Koniec przewijania: podziękowanie stoi, a napisów już nie widać.</summary>
        public float Duration => Math.Max(FinaleStopTime, RollGoneTime);

        public bool IsFinished(float t) => t >= Duration;

        /// <summary>Czas pojawiania się czasu ucieczki i podpowiedzi po końcu przewijania [s].</summary>
        public const float EndFadeTime = 0.67f;

        /// <summary>Widoczność czasu ucieczki i podpowiedzi (0–1): ukryte w trakcie przewijania, płynnie pojawiają się razem na końcu.</summary>
        public float EndFade(float t) => Math.Min(Math.Max((t - Duration) / EndFadeTime, 0f), 1f);

        /// <summary>Po ilu sekundach od końca przewijania pojawia się „Naciśnij dowolny klawisz” — najpierw sam czas (i komunikat).</summary>
        public const float HintDelay = 1.6f;

        /// <summary>Widoczność podpowiedzi o powrocie na start (0–1) — chwilę po czasie ucieczki.</summary>
        public float HintFade(float t) => EndFade(t - HintDelay);
    }
}
