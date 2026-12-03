using System;

namespace ToTheStars.Core.Game
{
    /// <summary>Prosty magazyn klucz → wartość (w grze PlayerPrefs, w testach słownik w pamięci).</summary>
    public interface IKeyValueStore
    {
        bool HasKey(string key);
        float GetFloat(string key, float fallback);
        void SetFloat(string key, float value);
        void DeleteKey(string key);
        void Save();
    }

    /// <summary>Wynik przejazdu: ucieczka (czas) albo rozbicie (część trasy).</summary>
    public readonly struct RunResult
    {
        public readonly bool Won;
        /// <summary>Przejechana część trasy 0–1.</summary>
        public readonly float Progress;
        /// <summary>Czas przejazdu [s].</summary>
        public readonly float Time;

        RunResult(bool won, float progress, float time)
        {
            Won = won;
            Progress = Math.Min(Math.Max(progress, 0f), 1f);
            Time = Math.Max(0f, time);
        }

        public static RunResult Escaped(float time) => new RunResult(true, 1f, time);
        public static RunResult Crashed(float progress, float time) => new RunResult(false, progress, time);
    }

    /// <summary>Ostatni wynik (pokazywany na ekranie startowym) i najlepszy czas ucieczki, zapisywane między uruchomieniami.</summary>
    public class ScoreKeeper
    {
        const string Prefix = "Wynik.";
        const string LastWonKey = Prefix + "Ostatni.Wygrana";
        const string LastProgressKey = Prefix + "Ostatni.Postep";
        const string LastTimeKey = Prefix + "Ostatni.Czas";
        const string LastRecordKey = Prefix + "Ostatni.Rekord";
        const string BestTimeKey = Prefix + "NajlepszyCzas";
        const string BestProgressKey = Prefix + "NajdalejProcent";
        const string LastAssistedKey = Prefix + "Ostatni.Niesmiertelnosc";

        readonly IKeyValueStore store;

        public ScoreKeeper(IKeyValueStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public RunResult? LastResult
        {
            get
            {
                if (!store.HasKey(LastWonKey)) return null;
                float time = store.GetFloat(LastTimeKey, 0f);
                return store.GetFloat(LastWonKey, 0f) > 0.5f
                    ? RunResult.Escaped(time)
                    : RunResult.Crashed(store.GetFloat(LastProgressKey, 0f), time);
            }
        }

        public bool LastWasRecord => store.GetFloat(LastRecordKey, 0f) > 0.5f;

        /// <summary>Ostatni przejazd był z nieśmiertelnością (kod K) — nie liczył się do rekordu.</summary>
        public bool LastWasAssisted => store.GetFloat(LastAssistedKey, 0f) > 0.5f;

        public float? BestTime => store.HasKey(BestTimeKey) ? store.GetFloat(BestTimeKey, 0f) : (float?)null;

        /// <summary>Najdalej przejechana część trasy (0–1) — rekord, dopóki nie ma żadnej ucieczki.</summary>
        public float? BestProgress => store.HasKey(BestProgressKey) ? store.GetFloat(BestProgressKey, 0f) : (float?)null;

        /// <summary>Jest jakiś rekord do wyczyszczenia (czas albo najdalszy %).</summary>
        public bool HasRecord => BestTime.HasValue || BestProgress.HasValue;

        /// <summary>
        /// Zapisuje wynik; zwraca true, gdy to nowy rekord: szybsza ucieczka, a przed pierwszą ucieczką — dalej przejechana trasa.
        /// Przejazd z nieśmiertelnością (<paramref name="assisted"/>) jest zapisywany jako ostatni wynik, ale rekordu nie zmienia.
        /// </summary>
        public bool Record(RunResult result, bool assisted = false)
        {
            bool record = false;
            if (!assisted)
            {
                if (result.Won)
                {
                    record = !BestTime.HasValue || result.Time < BestTime.Value;
                    if (record) store.SetFloat(BestTimeKey, result.Time);
                }
                else
                {
                    record = !BestTime.HasValue && (!BestProgress.HasValue || result.Progress > BestProgress.Value);
                    if (!BestProgress.HasValue || result.Progress > BestProgress.Value) store.SetFloat(BestProgressKey, result.Progress);
                }
            }

            store.SetFloat(LastWonKey, result.Won ? 1f : 0f);
            store.SetFloat(LastProgressKey, result.Progress);
            store.SetFloat(LastTimeKey, result.Time);
            store.SetFloat(LastRecordKey, record ? 1f : 0f);
            store.SetFloat(LastAssistedKey, assisted ? 1f : 0f);
            store.Save();
            return record;
        }

        /// <summary>Czyści rekord (czas i najdalszy %) — przycisk w opcjach. Ostatni wynik zostaje.</summary>
        public void ResetRecords()
        {
            store.DeleteKey(BestTimeKey);
            store.DeleteKey(BestProgressKey);
            store.SetFloat(LastRecordKey, 0f);
            store.Save();
        }
    }

    /// <summary>Opcje gracza zapisywane między uruchomieniami.</summary>
    public class GameOptions
    {
        const string CheatKey = "Opcje.KodP"; // nazwa klucza z czasów kodu P — zostaje, żeby nie zgubić zapisanego ustawienia
        const string MusicVolumeKey = "Opcje.Muzyka";
        readonly IKeyValueStore store;

        public GameOptions(IKeyValueStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>Tryb nieśmiertelności (klawisz K) dostępny — przełącznik w opcjach (domyślnie tak).</summary>
        public bool CheatEnabled
        {
            get => store.GetFloat(CheatKey, 1f) > 0.5f;
            set
            {
                store.SetFloat(CheatKey, value ? 1f : 0f);
                store.Save();
            }
        }

        /// <summary>Kod działa, gdy pozwala na to preset (wersja dla graczy może go całkiem wyłączyć) i jest włączony w opcjach.</summary>
        public bool CheatActive(bool presetAllows) => presetAllows && CheatEnabled;

        /// <summary>Głośność muzyki 0–1 (suwak w opcjach, domyślnie pełna) — mnożnik głośności z MusicDirector.</summary>
        public float MusicVolume
        {
            get => Math.Min(Math.Max(store.GetFloat(MusicVolumeKey, 1f), 0f), 1f);
            set
            {
                store.SetFloat(MusicVolumeKey, Math.Min(Math.Max(value, 0f), 1f));
                store.Save();
            }
        }
    }
}
