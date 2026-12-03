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
        [Tooltip("Utwór gry — od startu jazdy.")]
        [SerializeField] AudioClip runMusic;
        [Tooltip("Drugi utwór gry — gra, gdy skończy się pierwszy; po nim cisza.")]
        [SerializeField] AudioClip runMusicNext;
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
        /// <summary>Który utwór gry gra (0 — pierwszy, 1 — drugi, −1 — żaden).</summary>
        public int RunTrackIndex { get; private set; } = -1;
        /// <summary>Głośność wyjściowa przy pełnym poziomie: głośność główna × suwak „Głośność muzyki” z opcji.</summary>
        public float VolumeScale => volume * (director != null && director.Options != null ? director.Options.MusicVolume : 1f);

        public void Configure(FinaleDirector flow, PlayerController ship, AudioClip menu, AudioClip[] run, float volume, float fadeTime)
        {
            director = flow;
            player = ship;
            menuMusic = menu;
            runMusic = run != null && run.Length > 0 ? run[0] : null;
            runMusicNext = run != null && run.Length > 1 ? run[1] : null;
            this.volume = volume;
            this.fadeTime = fadeTime;
            if (menuSource != null) menuSource.clip = menu;
            if (runSource != null) runSource.clip = runMusic;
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

            // finał (start z rampy, napisy): czas jazdy stoi — muzyka gra swobodnie, bez cofania do zamrożonej chwili
            if (track == MusicTrack.Run && !MusicModel.FollowsRunClock(state))
            {
                if (!runSource.isPlaying)
                {
                    if (RunTrackIndex == 0 && runMusicNext != null) PlayRun(runMusicNext, 0f, 1); // drugi utwór po pierwszym
                    else RunTrackIndex = -1;                                                       // po ostatnim — cisza
                }
                runSource.volume = runLevel * VolumeScale;
                return;
            }

            // jazda: utwory po kolei (drugi po pierwszym, potem cisza), start od razu na pełnej głośności, czas = czas jazdy
            var (index, trackTime) = track == MusicTrack.Run
                ? MusicModel.RunPlaylistAt(runTime, new[] { Length(runMusic), Length(runMusicNext) })
                : (-1, 0f);
            if (index >= 0)
            {
                var clip = index == 0 ? runMusic : runMusicNext;
                // utwór właśnie dobiegł końca (czas jazdy jeszcze go nie przekroczył) — nie wznawiamy ostatnich milisekund
                bool justEnded = runSource.clip == clip && !runSource.isPlaying && trackTime > clip.length - 0.25f;
                if (!justEnded && (runSource.clip != clip || !runSource.isPlaying)) PlayRun(clip, trackTime, index);
                else if (MusicModel.NeedsResync(runSource.time, trackTime, clip.length))
                    runSource.time = trackTime;
                RunTrackIndex = index;
            }
            else
            {
                // menu / cisza przed startem / po zderzeniu — wyciszenie; po ostatnim utworze cisza
                runLevel = Drive(runSource, false, runLevel, dt);
                if (track == MusicTrack.Run) RunTrackIndex = -1;
            }
            runSource.volume = runLevel * VolumeScale;
        }

        static float Length(AudioClip clip) => clip != null ? clip.length : 0f;

        void PlayRun(AudioClip clip, float time, int index)
        {
            runSource.Stop();
            runSource.clip = clip;
            runSource.time = Mathf.Clamp(time, 0f, clip.length - 0.01f);
            runSource.Play();
            runLevel = 1f;
            RunTrackIndex = index;
        }

        /// <summary>Włącza / wycisza i zatrzymuje źródło; zwraca nowy poziom głośności 0–1.</summary>
        float Drive(AudioSource source, bool on, float level, float dt)
        {
            if (on && source.clip != null && !source.isPlaying) source.Play();
            level = MusicModel.Fade(level, on ? 1f : 0f, dt, fadeTime);
            source.volume = level * VolumeScale;
            if (!on && level <= 0f && source.isPlaying) source.Stop();
            return level;
        }
    }
}
