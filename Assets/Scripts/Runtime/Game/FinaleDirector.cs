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
        [Tooltip("Ile sekund po rozbiciu wraca ekran startowy.")]
        [SerializeField] float crashReturnDelay = 1f;
        [SerializeField] StartMenu startMenu;
        [SerializeField] GameHud hud;

        [NonSerialized] readonly FinaleSettings fallbackFinale = new FinaleSettings();
        [NonSerialized] readonly DebugSettings fallbackDebug = new DebugSettings();

        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        TuningBinding tuning;
        GameStateMachine machine;
        LaunchSequence launch;
        GameObject stars;
        Material starsInstance, skyInstance;
        Camera cam;
        float exposure0 = 1f, atmosphere0 = 1f, sunIntensity0 = 1f, ambientIntensity0 = 1f;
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
            Store ??= new PlayerPrefsStore();
            Scores = new ScoreKeeper(Store);
            Options = new GameOptions(Store);
            if (player != null) player.Crashed += OnCrashed;

            startMenu.StartPressed += StartRun;
            if (machine.State == GameState.Menu)
            {
                if (player != null) player.SetHeld(true);
                startMenu.Show(Scores, Options, DebugOptions.cheatsEnabled);
            }
            else if (player != null && terrain != null)
            {
                hud.Show(player, TrackLength);
            }
        }

        /// <summary>Start przejazdu z ekranu startowego (przycisk „UCIEKAJ!” lub Enter).</summary>
        public void StartRun()
        {
            if (!machine.StartRun()) return;
            player.SetHeld(false);
            startMenu.Hide();
            hud.Show(player, TrackLength);
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (player != null) player.Crashed -= OnCrashed;
            if (starsInstance != null) Destroy(starsInstance);
            if (skyInstance != null) Destroy(skyInstance);
        }

        void OnCrashed(Core.Obstacles.IObstacle _)
        {
            if (!machine.Crash()) return;
            Scores.Record(RunResult.Crashed(HudModel.Progress(player.State.Z, TrackLength), player.SimulationTime));
            if (returnToMenuAfterCrash) Invoke(nameof(ReloadScene), crashReturnDelay);
        }

        void ReloadScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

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
                if (keyboard != null && keyboard.pKey.wasPressedThisFrame) ActivateCheat();
                if (!player.IsCrashed && FinaleOptions.IsFinishReached(player.State.Z, terrain.FieldSettings.trackLength))
                    BeginFinale();
                return;
            }

            if (machine.State == GameState.Crashed) return;
            machine.Tick(Time.deltaTime);
            ApplyFinale(machine.TimeSinceLaunch);

            if (machine.State == GameState.Finished && restartOnKey && AnyKeyPressed())
                ReloadScene();
        }

        /// <summary>Kod testowy: nieśmiertelność + przeniesienie tuż przed górę końcową. Nic nie robi, gdy wyłączony w presecie lub w opcjach.</summary>
        public bool ActivateCheat()
        {
            if (!CheatActive || machine.State != GameState.Playing || player == null || !player.IsReady) return false;
            player.SetInvincible(true);
            player.WarpTo(DebugOptions.WarpZ(terrain.FieldSettings.MountainStart, player.State.Z));
            return true;
        }

        public void BeginFinale()
        {
            if (!machine.ReachFinish()) return;
            player.Freeze();
            Scores?.Record(RunResult.Escaped(player.SimulationTime));
            if (hud != null) hud.Hide();
            var s = player.State;
            launch = new LaunchSequence(player.transform.position, new Vector3(s.VX, s.VY, s.VZ), FinaleOptions);
            if (cameraFollow != null) cameraFollow.Watch(player.transform);
            PrepareSky();
            CreateStars();
            ApplyFinale(0f);
        }

        void OnStateChanged(GameState state)
        {
            if (state != GameState.Credits || credits == null) return;
            credits.Begin(FinaleOptions.creditsSpeed);
            machine.SetCreditsDuration(credits.Duration);
        }

        // ---------- wygląd finału ----------

        void ApplyFinale(float t)
        {
            player.transform.SetPositionAndRotation(launch.PositionAt(t), Quaternion.Euler(-launch.PitchAt(t), 0f, 0f));

            float sky = launch.SkyBlend(t);
            if (skyInstance != null)
            {
                if (skyInstance.HasProperty(ExposureId)) skyInstance.SetFloat(ExposureId, Mathf.Lerp(exposure0, 0.03f, sky));
                if (skyInstance.HasProperty(AtmosphereId)) skyInstance.SetFloat(AtmosphereId, Mathf.Lerp(atmosphere0, 0f, sky));
            }
            if (sun != null) sun.intensity = Mathf.Lerp(sunIntensity0, sunIntensity0 * 0.3f, sky);
            RenderSettings.ambientLight = Color.Lerp(ambient0, spaceColor * 4f, sky);
            RenderSettings.ambientIntensity = Mathf.Lerp(ambientIntensity0, 0.35f, sky);
            RenderSettings.fogColor = Color.Lerp(fog0, spaceColor, sky);
            if (cam != null && cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = Color.Lerp(background0, spaceColor, sky);

            if (stars != null)
            {
                stars.transform.position = cam != null ? cam.transform.position : Vector3.zero;
                var c = Color.white;
                c.a = launch.StarsAlpha(t);
                starsInstance.SetColor(BaseColorId, c);
                starsInstance.color = c;
                stars.SetActive(c.a > 0.001f);
            }
        }

        void PrepareSky()
        {
            cam = cameraFollow != null ? cameraFollow.GetComponent<Camera>() : Camera.main;
            if (sun == null) sun = RenderSettings.sun;
            if (sun != null) sunIntensity0 = sun.intensity;
            ambient0 = RenderSettings.ambientLight;
            ambientIntensity0 = RenderSettings.ambientIntensity;
            fog0 = RenderSettings.fogColor;
            if (cam != null) background0 = cam.backgroundColor;

            // kopia materiału nieba — zmieniamy tylko ją (asset zostaje nietknięty)
            if (RenderSettings.skybox != null)
            {
                skyInstance = new Material(RenderSettings.skybox);
                if (skyInstance.HasProperty(ExposureId)) exposure0 = skyInstance.GetFloat(ExposureId);
                if (skyInstance.HasProperty(AtmosphereId)) atmosphere0 = skyInstance.GetFloat(AtmosphereId);
                RenderSettings.skybox = skyInstance;
            }
        }

        void CreateStars()
        {
            float radius = cam != null ? cam.farClipPlane * 0.85f : 800f;
            var mesh = MeshDataConverter.ToMesh(StarFieldBuilder.Build(starCount, radius, radius * 0.0028f, 7), "Stars");
            stars = new GameObject("Stars");
            stars.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = stars.AddComponent<MeshRenderer>();
            starsInstance = starsMaterial != null ? new Material(starsMaterial) : CreateStarsMaterial();
            r.sharedMaterial = starsInstance;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            stars.SetActive(false);
        }

        static Material CreateStarsMaterial()
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Stars (runtime)" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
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
