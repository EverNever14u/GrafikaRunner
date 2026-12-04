using System;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.CameraRig;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Humble Object finału (logika w <see cref="GameStateMachine"/> i <see cref="LaunchSequence"/>):
    /// wjazd na szczyt góry → statek odlatuje w gwiazdy (kamera zostaje i patrzy), niebo przechodzi w kosmos,
    /// pojawiają się gwiazdy, wjeżdżają napisy końcowe; po nich dowolny klawisz = nowa losowa trasa.
    /// Kod testowy P (wyłączany w presecie: Debug / testy): nieśmiertelność + przeniesienie tuż przed górę.
    /// </summary>
    public class FinaleDirector : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] TerrainGenerator terrain;
        [SerializeField] CameraFollow cameraFollow;
        [SerializeField] CreditsRoller credits;
        [SerializeField] Light sun;
        [Tooltip("Materiał gwiazd (przezroczysty, unlit). Puste = tworzony w locie.")]
        [SerializeField] Material starsMaterial;
        [SerializeField] int starCount = 1500;
        [Tooltip("Kolor tła / mgły w kosmosie.")]
        [SerializeField] Color spaceColor = new Color(0.01f, 0.012f, 0.03f);
        [Tooltip("Po napisach dowolny klawisz wczytuje scenę od nowa (ekran startowy, nowa losowa trasa).")]
        [SerializeField] bool restartOnKey = true;

        [Header("Ekran startowy, HUD, wyniki")]
        [Tooltip("Gra zaczyna się od ekranu startowego (statek czeka na starcie). W testach wyłączone.")]
        [SerializeField] bool startInMenu;
        [Tooltip("Po rozbiciu wczytaj scenę od nowa (ekran startowy z ostatnim wynikiem, nowa trasa).")]
        [SerializeField] bool returnToMenuAfterCrash;
        [Tooltip("Ile sekund po rozbiciu widać wypadek, zanim ekran zacznie się ściemniać (potem płynnie do ekranu startowego).")]
        [SerializeField] float crashReturnDelay = 1f;
        [SerializeField] StartMenu startMenu;
        [SerializeField] GameHud hud;
        [Tooltip("Czarna zasłona do płynnego przejścia do ekranu startowego (po rozbiciu i po napisach).")]
        [SerializeField] ScreenFader fader;

        [NonSerialized] readonly FinaleSettings fallbackFinale = new FinaleSettings();
        [NonSerialized] readonly DebugSettings fallbackDebug = new DebugSettings();

        static readonly int ExposureId = Shader.PropertyToID("_Exposure");

        TuningBinding tuning;
        GameStateMachine machine;
        LaunchSequence launch;
        StarDome stars;
        float stars0, fogStart0, fogEnd0;
        Material skyInstance;
        Camera cam;
        float exposure0 = 1f, sunIntensity0 = 1f, ambientIntensity0 = 1f;
        Color ambient0, fog0, background0;

        public FinaleSettings FinaleOptions => tuning?.Current != null ? tuning.Current.Finale : fallbackFinale;
        public DebugSettings DebugOptions => tuning?.Current != null ? tuning.Current.Debug : fallbackDebug;
        public GameStateMachine Machine => machine;
        public GameState State => machine.State;
        public CreditsRoller Credits => credits;
        public StartMenu Menu => startMenu;
        public GameHud Hud => hud;
        public ScoreKeeper Scores { get; private set; }
        public GameOptions Options { get; private set; }

        /// <summary>Magazyn wyników i opcji (domyślnie PlayerPrefs; w testach można podmienić przed Start).</summary>
        public IKeyValueStore Store { get; set; }

        bool CheatActive => Options.CheatActive(DebugOptions.cheatsEnabled);
        float TrackLength => terrain.FieldSettings.trackLength;

        void Awake()
        {
            tuning = new TuningBinding(() => { });
            machine = new GameStateMachine(FinaleOptions, startInMenu);
            machine.Changed += OnStateChanged;
        }

        /// <summary>Co robi przycisk „Wyjdź”: w buildzie zamyka grę, w edytorze kończy Play Mode (testy podstawiają własną akcję).</summary>
        public Action QuitAction { get; set; } = QuitGame;

        public ScreenFader Fader => fader;
        /// <summary>Wczytanie sceny od nowa (ekran startowy, nowa trasa) — w testach można podmienić.</summary>
        public Action ReloadAction { get; set; } = ReloadActiveScene;
        public bool ReturnToMenuAfterCrash { get => returnToMenuAfterCrash; set => returnToMenuAfterCrash = value; }
        public float CrashReturnDelay { get => crashReturnDelay; set => crashReturnDelay = Mathf.Max(0f, value); }

        static void ReloadActiveScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Włącza ekran startowy (przed Start — np. w testach).</summary>
        public void UseStartMenu(bool value)
        {
            startInMenu = value;
            machine = new GameStateMachine(FinaleOptions, startInMenu);
            machine.Changed += OnStateChanged;
        }

        void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow>();
            if (credits == null && !TryGetComponent(out credits)) credits = gameObject.AddComponent<CreditsRoller>();
            if (startMenu == null && !TryGetComponent(out startMenu)) startMenu = gameObject.AddComponent<StartMenu>();
            if (hud == null && !TryGetComponent(out hud)) hud = gameObject.AddComponent<GameHud>();
            if (fader == null && !TryGetComponent(out fader)) fader = gameObject.AddComponent<ScreenFader>();
            Store ??= new PlayerPrefsStore();
            Scores = new ScoreKeeper(Store);
            Options = new GameOptions(Store);
            if (player != null) player.Crashed += OnCrashed;

            startMenu.StartPressed += StartRun;
            startMenu.ExitPressed += () => QuitAction?.Invoke();
            if (machine.State == GameState.Menu)
            {
                if (player != null) player.SetHeld(true);
                startMenu.Show(Scores, Options, DebugOptions.cheatsEnabled);
            }
            else if (player != null && terrain != null)
            {
                hud.Assist = assist;
                hud.Show(player, TrackLength);
            }
        }

        /// <summary>Start przejazdu z ekranu startowego (przycisk „UCIEKAJ!” lub Enter).</summary>
        public void StartRun()
        {
            if (!machine.StartRun()) return;
            player.SetHeld(false);
            startMenu.Hide();
            hud.Assist = assist;
            hud.Show(player, TrackLength);
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (player != null) player.Crashed -= OnCrashed;
            if (skyInstance != null) Destroy(skyInstance);
        }

        void OnCrashed(Core.Obstacles.IObstacle _)
        {
            if (!machine.Crash()) return;
            Scores.Record(RunResult.Crashed(HudModel.Progress(player.State.Z, TrackLength), player.SimulationTime), assist.Used);
            if (returnToMenuAfterCrash) Invoke(nameof(ReturnToMenu), crashReturnDelay);
        }

        /// <summary>Płynny powrót do ekranu startowego: ściemnienie, za czernią wczytanie sceny, potem rozjaśnienie menu.</summary>
        void ReturnToMenu()
        {
            if (fader == null) { ReloadAction?.Invoke(); return; }
            fader.FadeOutThen(() =>
            {
                ScreenFader.FadeInOnNextLoad = true;
                ReloadAction?.Invoke();
            });
        }

        void Update()
        {
            if (player == null || terrain == null || !player.IsReady) return;

            if (machine.State == GameState.Menu)
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) startMenu.PressStart();
                return;
            }

            if (machine.State == GameState.Playing)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && keyboard.kKey.wasPressedThisFrame) ActivateInvincibility(); // K, nie O — O łatwo pomylić z zerem
                if (!player.IsCrashed && FinaleOptions.IsFinishReached(player.State.Z, terrain.FieldSettings.trackLength))
                    BeginFinale();
                return;
            }

            if (machine.State == GameState.Crashed) return;
            machine.Tick(Time.deltaTime);
            ApplyFinale(machine.TimeSinceLaunch);

            // restart dopiero, gdy pojawi się „Naciśnij dowolny klawisz” (najpierw sam czas)
            if (machine.State == GameState.Finished && restartOnKey && (credits == null || credits.HintShown) && AnyKeyPressed())
                ReturnToMenu(); // drugi klawisz w trakcie ściemniania nic nie robi (FadeOutThen tylko raz)
        }

        /// <summary>
        /// Kod testowy (klawisz K): włącza / wyłącza samą nieśmiertelność, bez przeniesienia — do testowania przeszkód na trasie.
        /// Działa tylko w trakcie jazdy i gdy kody są włączone; gdy choć raz włączona, przejazd nie liczy się do rekordu. Zwraca true, gdy kod zadziałał.
        /// </summary>
        public bool ActivateInvincibility()
        {
            if (!CheatActive || machine.State != GameState.Playing || player == null || !player.IsReady) return false;
            if (player.Invincible != assist.Invincible) assist.EnableInvincibility(); // włączona z zewnątrz — O ją wyłącza
            player.SetInvincible(assist.ToggleInvincibility());
            return true;
        }

        public void BeginFinale()
        {
            if (!machine.ReachFinish()) return;
            player.Freeze();
            escapeTime = player.SimulationTime;
            bool record = Scores != null && Scores.Record(RunResult.Escaped(escapeTime), assist.Used);
            finishNote = GameTexts.FinishNote(record, assist.Used);
            if (hud != null) hud.Hide();
            var s = player.State;
            launch = new LaunchSequence(player.transform.position, new Vector3(s.VX, s.VY, s.VZ), FinaleOptions);
            launchStartY = player.transform.position.y;
            cameraReleased = false; // kamera jeszcze chwilę jedzie za statkiem (ApplyFinale)
            PrepareSky();
            CreateStars();
            ApplyFinale(0f);
        }

        void OnStateChanged(GameState state)
        {
            if (state != GameState.Credits || credits == null) return;
            credits.Begin(FinaleOptions.creditsSpeed, escapeTime, finishNote);
            machine.SetCreditsDuration(credits.Duration);
        }

        // ---------- wygląd finału ----------

        float launchStartY;
        /// <summary>Czas ucieczki (zapamiętany przy starcie finału) — pokazywany w napisach końcowych.</summary>
        float escapeTime;
        /// <summary>Komunikat pod czasem w napisach: nowy rekord / przejazd z nieśmiertelnością.</summary>
        string finishNote = "";
        /// <summary>Nieśmiertelność w tym przejeździe (kod K) — gdy choć raz włączona, przejazd nie liczy się do rekordu.</summary>
        readonly RunAssist assist = new RunAssist();
        bool cameraReleased;

        /// <summary>Czy kamera przestała już jechać za statkiem i tylko patrzy, jak odlatuje.</summary>
        public bool CameraReleased => cameraReleased;

        void ApplyFinale(float t)
        {
            Vector3 position = launch.PositionAt(t);
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(-launch.PitchAt(t), 0f, 0f));

            // kamera jedzie za statkiem, aż oddali się od powierzchni — potem zostaje i patrzy, jak znika w gwiazdach
            if (!cameraReleased && FinaleOptions.ShouldReleaseCamera(t, position.y - launchStartY))
            {
                cameraReleased = true;
                if (cameraFollow != null) cameraFollow.Watch(player.transform);
            }

            float sky = launch.SkyBlend(t);
            if (skyInstance != null)
            {
                if (skyInstance.HasProperty(ExposureId)) skyInstance.SetFloat(ExposureId, Mathf.Lerp(exposure0, 0.03f, sky));
            }
            if (sun != null) sun.intensity = Mathf.Lerp(sunIntensity0, sunIntensity0 * 0.3f, sky);
            RenderSettings.ambientLight = Color.Lerp(ambient0, spaceColor * 4f, sky);
            RenderSettings.ambientIntensity = Mathf.Lerp(ambientIntensity0, 0.35f, sky);
            RenderSettings.fogColor = Color.Lerp(fog0, spaceColor, sky);
            if (cam != null && cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = Color.Lerp(background0, spaceColor, sky);

            // mgła rozsuwa się w kosmosie (statek ma znikać wśród gwiazd, a nie we mgle)
            RenderSettings.fogStartDistance = Mathf.Lerp(fogStart0, 4000f, sky);
            RenderSettings.fogEndDistance = Mathf.Lerp(fogEnd0, 8000f, sky);

            if (stars != null) stars.SetAlpha(Mathf.Max(stars0, launch.StarsAlpha(t)));
        }

        void PrepareSky()
        {
            cam = cameraFollow != null ? cameraFollow.GetComponent<Camera>() : Camera.main;
            if (sun == null) sun = RenderSettings.sun;
            if (sun != null) sunIntensity0 = sun.intensity;
            ambient0 = RenderSettings.ambientLight;
            ambientIntensity0 = RenderSettings.ambientIntensity;
            fog0 = RenderSettings.fogColor;
            fogStart0 = RenderSettings.fogStartDistance;
            fogEnd0 = RenderSettings.fogEndDistance;
            if (cam != null) background0 = cam.backgroundColor;

            // kopia materiału nieba — zmieniamy tylko ją (asset zostaje nietknięty)
            if (RenderSettings.skybox != null)
            {
                skyInstance = new Material(RenderSettings.skybox);
                if (skyInstance.HasProperty(ExposureId)) exposure0 = skyInstance.GetFloat(ExposureId);
                RenderSettings.skybox = skyInstance;
            }
        }

        void CreateStars()
        {
            // wspólna kopuła gwiazd (ta sama co w nocy na starcie)
            stars = StarDome.Ensure(cam, starsMaterial, starCount);
            stars0 = stars.Alpha;
        }

        static bool AnyKeyPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
        }
    }
}
