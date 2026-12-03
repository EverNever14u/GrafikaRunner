using System;
using System.Globalization;

namespace ToTheStars.Core.Game
{
    /// <summary>Teksty interfejsu (po polsku).</summary>
    public static class GameTexts
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Czas jako m:ss.d.</summary>
        public static string Time(float seconds)
        {
            int tenths = (int)Math.Round(Math.Max(0f, seconds) * 10f);
            int minutes = tenths / 600;
            float rest = (tenths % 600) / 10f;
            return minutes.ToString(Inv) + ":" + rest.ToString("00.0", Inv);
        }

        public static string Result(RunResult result, bool wasRecord, bool assisted = false)
        {
            string text = result.Won
                ? $"Ucieczka udana! Czas: {Time(result.Time)}"
                : $"Rozbity na {Percent(result.Progress)}% trasy";
            if (assisted) return text + " — nie wliczono do rekordu";
            return text + (wasRecord ? " — nowy rekord!" : "");
        }

        static string Percent(float progress) => Math.Round(progress * 100f).ToString(Inv);

        /// <summary>Rekord na ekranie startowym: czas ucieczki, a dopóki nie ma żadnej ucieczki — najdalej przejechany % trasy.</summary>
        public static string Best(float? bestTime, float? bestProgress)
        {
            if (bestTime.HasValue) return Time(bestTime.Value);
            if (bestProgress.HasValue) return Percent(bestProgress.Value) + "% trasy";
            return "—";
        }

        /// <summary>Biały napis w HUD pod „Nieśmiertelność” po kodzie O — zostaje także po wyłączeniu nieśmiertelności.</summary>
        public const string NotCountedNote = "Wynik nie liczy się do rekordu";

        /// <summary>Komunikat pod czasem na końcu gry: nowy rekord albo przejazd z nieśmiertelnością (nie liczy się).</summary>
        public static string FinishNote(bool wasRecord, bool assisted)
        {
            if (assisted) return "Nieśmiertelność — czas nie wlicza się do rekordu";
            return wasRecord ? "Nowy rekord!" : "";
        }

        /// <summary>Czas ucieczki pod podziękowaniem w napisach końcowych.</summary>
        public static string YourTime(float seconds) => "Twój czas: " + Time(seconds);

        public static string BestTime(float? seconds) => "Rekord: " + (seconds.HasValue ? Time(seconds.Value) : "—");

        public static string Speed(float metresPerSecond) => Math.Round(metresPerSecond * 3.6f).ToString(Inv) + " km/h";
    }

    /// <summary>Wartości wskaźników HUD.</summary>
    public static class HudModel
    {
        public static float Progress(float z, float trackLength) =>
            trackLength <= 0f ? 0f : Math.Min(Math.Max(z / trackLength, 0f), 1f);

        /// <summary>Naładowanie teleportu 0–1 (1 = gotowy).</summary>
        public static float DashCharge(float cooldownLeft, float cooldown) =>
            cooldown <= 0f ? 1f : 1f - Math.Min(Math.Max(cooldownLeft / cooldown, 0f), 1f);

        public static string DashLabel(float cooldownLeft) =>
            cooldownLeft <= 0f ? "Teleport gotowy" : "Teleport za " + cooldownLeft.ToString("F1", CultureInfo.InvariantCulture) + " s";
    }
}
