using System;
using UnityEngine;

namespace ToTheStars.Runtime.Config
{
    /// <summary>
    /// Obiekt w scenie wskazujący aktywny preset <see cref="GameTuning"/> — przełączanie presetów jednym polem.
    /// Komponenty pobierają strojenie przez <see cref="FindActiveTuning"/>; bez GameConfig w scenie
    /// (np. w testach) używają własnych wartości domyślnych.
    /// </summary>
    public class GameConfig : MonoBehaviour
    {
        [Tooltip("Aktywny preset strojenia gry.")]
        [SerializeField] GameTuning tuning;

        public GameTuning Tuning => tuning;

        /// <summary>Zmiana aktywnego presetu (w dowolnym GameConfig).</summary>
        public static event Action<GameTuning> ActiveTuningChanged;

        public void SetTuning(GameTuning value)
        {
            if (tuning == value) return;
            tuning = value;
            ActiveTuningChanged?.Invoke(tuning);
        }

        public static GameTuning FindActiveTuning()
        {
            var config = FindFirstObjectByType<GameConfig>();
            return config != null ? config.tuning : null;
        }

        GameTuning lastValidated;

        void OnValidate()
        {
            // zmiana pola w Inspectorze podczas gry
            if (!Application.isPlaying || lastValidated == tuning) return;
            lastValidated = tuning;
            ActiveTuningChanged?.Invoke(tuning);
        }

        void Awake() => lastValidated = tuning;

        /// <summary>Przy wyłączonym domain reload statyczne zdarzenia przeżywają restart Play Mode — czyścimy je.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ActiveTuningChanged = null;
    }
}
