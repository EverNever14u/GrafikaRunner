using ToTheStars.Core.Game;
using ToTheStars.Runtime.Player;
using UnityEngine;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Muzyka (<see cref="MusicModel"/>): utwór menu w pętli na ekranie startowym (wycisza się po starcie), utwór gry od
    /// pierwszej chwili jazdy — jego czas jest trzymany równo z czasem jazdy, więc drop trafia we wschód słońca
    /// (<see cref="VisualSettings.sunHorizonTime"/>). Po zderzeniu muzyka cichnie. Obiekt „Music” w scenie — utwory i głośność
    /// ustawia się w Inspectorze.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        [SerializeField] AudioClip menuMusic;
        [SerializeField] AudioClip runMusic;
        [SerializeField, Range(0f, 1f)] float volume = 0.8f;
        [Tooltip("Czas wyciszania utworu [s].")]
        [SerializeField, Min(0f)] float fadeTime = 1.5f;
        [SerializeField] FinaleDirector director;
        [SerializeField] PlayerController player;

        AudioSource menuSource, runSource;
        float menuLevel, runLevel;

        public bool MenuPlaying => menuSource != null && menuSource.isPlaying;
        public bool RunPlaying => runSource != null && runSource.isPlaying;
        public float RunTime => runSource != null ? runSource.time : 0f;

        public void Configure(FinaleDirector flow, PlayerController ship, AudioClip menu, AudioClip run, float volume, float fadeTime)
        {
            director = flow;
            player = ship;
            menuMusic = menu;
            runMusic = run;
            this.volume = volume;
            this.fadeTime = fadeTime;
            if (menuSource != null) menuSource.clip = menu;
            if (runSource != null) runSource.clip = run;
        }

        void Awake()
        {
            menuSource = CreateSource("Menu", menuMusic, loop: true);
            runSource = CreateSource("Run", runMusic, loop: false);
        }

        AudioSource CreateSource(string name, AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f; // muzyka — bez położenia w przestrzeni
            source.volume = 0f;
            return source;
        }

        void Update()
        {
            if (director == null) director = FindFirstObjectByType<FinaleDirector>();
            if (player == null) player = FindFirstObjectByType<PlayerController>();

            var state = director != null ? director.State : GameState.Menu;
            float runTime = player != null ? player.SimulationTime : 0f;
            var track = MusicModel.TrackFor(state, runTime);
            float dt = Time.unscaledDeltaTime;

            // menu: w pętli, wycisza się po starcie
            menuLevel = Drive(menuSource, track == MusicTrack.Menu, menuLevel, dt);

            // gra: start od razu na pełnej głośności (utwór ma własne intro), czas = czas jazdy
            if (track == MusicTrack.Run && runSource.clip != null)
            {
                float length = runSource.clip.length;
                if (!runSource.isPlaying && runTime < length)
                {
                    runSource.time = Mathf.Clamp(runTime, 0f, length - 0.01f);
                    runSource.Play();
                    runLevel = 1f;
                }
                else if (runSource.isPlaying && MusicModel.NeedsResync(runSource.time, runTime, length))
                    runSource.time = runTime;
            }
            else runLevel = Drive(runSource, false, runLevel, dt);
            runSource.volume = runLevel * volume;
        }

        /// <summary>Włącza / wycisza i zatrzymuje źródło; zwraca nowy poziom głośności 0–1.</summary>
        float Drive(AudioSource source, bool on, float level, float dt)
        {
            if (on && source.clip != null && !source.isPlaying) source.Play();
            level = MusicModel.Fade(level, on ? 1f : 0f, dt, fadeTime);
            source.volume = level * volume;
            if (!on && level <= 0f && source.isPlaying) source.Stop();
            return level;
        }
    }
}
