using System;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Obstacles;
using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.Player
{
    /// <summary>
    /// Humble Object: cała logika ruchu jest w <see cref="PlayerMotionModel"/>.
    /// Ten komponent tylko czyta wejście, wywołuje model w FixedUpdate i ustawia transform
    /// (z interpolacją między krokami fizyki, żeby ruch był płynny przy każdym FPS).
    /// Ruch i boost pochodzą z aktywnego <see cref="GameTuning"/>; zmiana w trakcie gry działa od razu, bez restartu.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] TerrainGenerator terrain;
        [SerializeField] float startZ = 5f;
        [Tooltip("Odstęp od krawędzi pasa trasy, żeby model gracza nie wjeżdżał w skarpę.")]
        [SerializeField] float edgeMargin = 1f;
        [SerializeField] float rotationSharpness = 12f;
        [Tooltip("Jak mocno statek odwraca dziób w stronę ruchu bocznego (0 = zawsze prosto, 1 = dokładnie wg prędkości).")]
        [Range(0f, 1f)] [SerializeField] float yawInfluence = 0.35f;
        [SerializeField] bool showDebug = true;

        // wartości domyślne, gdy w scenie nie ma GameConfig (np. w testach)
        [NonSerialized] readonly MotionSettings fallbackMotion = new MotionSettings();
        [NonSerialized] readonly BoostSettings fallbackBoost = new BoostSettings();
        [NonSerialized] readonly ProgressionSettings fallbackProgression = new ProgressionSettings();

        [NonSerialized] readonly ObstacleSettings fallbackObstacles = new ObstacleSettings();

        IPlayerInputSource input = new DevicePlayerInput();
        TuningBinding tuning;
        PlayerMotionModel model;
        PlayerState state;
        PlayerState previous;
        ObstacleSpawner obstacles;

        public PlayerState State => state;
        public bool IsReady => model != null;
        public bool IsCrashed { get; private set; }

        /// <summary>Czas symulacji od startu przejazdu [s] — wspólny zegar przeszkód ruchomych.</summary>
        public float SimulationTime { get; private set; }

        /// <summary>Czas symulacji interpolowany do bieżącej klatki (płynny ruch modeli przeszkód).</summary>
        public float VisualTime => IsCrashed ? SimulationTime : SimulationTime + Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);

        /// <summary>Uderzenie w przeszkodę (koniec przejazdu).</summary>
        public event Action<IObstacle> Crashed;
        /// <summary>Teleport w bok: stan tuż przed i tuż po przeskoku (wywoływane w kroku fizyki, przed ruchem modelu).</summary>
        public event Action<PlayerState, PlayerState> Teleported;

        MotionSettings Motion => tuning?.Current != null ? tuning.Current.Motion : fallbackMotion;
        ObstacleSettings Obstacles => tuning?.Current != null ? tuning.Current.Obstacles : fallbackObstacles;
        BoostSettings Boost => tuning?.Current != null ? tuning.Current.Boost : fallbackBoost;
        BoostType BoostKind => tuning?.Current != null ? tuning.Current.BoostType : BoostFactory.DefaultType;
        ProgressionSettings Progression => tuning?.Current != null ? tuning.Current.Progression : fallbackProgression;

        void Awake() => tuning = new TuningBinding(OnTuningChanged);

        public void SetInputSource(IPlayerInputSource source) => input = source;

        /// <summary>Gracz trzyma podgląd dasha (Shift).</summary>
        public bool DashPreviewHeld => input != null && input.DashPreviewHeld;

        /// <summary>Czas ładowania teleportu [s].</summary>
        public float DashCooldown => model != null ? model.Settings.dashCooldown : Motion.dashCooldown;

        /// <summary>Dash (teleport) można teraz wykonać — nie ładuje się.</summary>
        public bool DashReady => state.DashCooldownLeft <= 0f;
        /// <summary>Czas jazdy od ostatniego teleportu [s] (dawno = +∞).</summary>
        public float TimeSinceDash => DashPreviewRule.TimeSinceDash(state.DashCooldownLeft, Motion.dashCooldown);

        /// <summary>Gdzie skończyłby się dash w danym kierunku z bieżącego stanu i czy po drodze jest przeszkoda.</summary>
        public DashPrediction PredictDash(int direction) =>
            DashPredictor.Predict(model, state, direction, SimulationTime, obstacles != null ? obstacles.Field : null, Obstacles);

        public void SetObstacles(ObstacleSpawner spawner) => obstacles = spawner;

        public void Initialize(TerrainGenerator generator)
        {
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
            terrain = generator;
            terrain.Generated += OnTerrainGenerated;
            Restart();
        }

        public void Restart()
        {
            RebuildModel();
            state = previous = model.CreateStartState(startZ);
            IsCrashed = false;
            IsFrozen = false;
            SimulationTime = 0f;
            ApplyTransform(1f, snapRotation: true);
        }

        /// <summary>Nieśmiertelność (kod testowy K): przeszkody nie rozbijają statku.</summary>
        public bool Invincible { get; private set; }

        public void SetInvincible(bool value) => Invincible = value;

        /// <summary>Symulacja zatrzymana — statkiem steruje finał (start w gwiazdy).</summary>
        public bool IsFrozen { get; private set; }

        public void Freeze() => IsFrozen = true;

        /// <summary>Statek czeka na starcie (ekran startowy) — symulacja i czas przejazdu stoją.</summary>
        public bool IsHeld { get; private set; }

        public void SetHeld(bool held) => IsHeld = held;

        /// <summary>Przeniesienie na zadane z (środek toru, na terenie), z zachowaniem prędkości postępowej.</summary>
        public void WarpTo(float z)
        {
            if (model == null || IsFrozen) return;
            var start = model.CreateStartState(z);
            float speed = Mathf.Max(state.VZ, start.VZ);
            var ground = terrain.Field.Sample(0f, z);
            state = previous = new PlayerState(0f, ground.Height, z, speed, speed * ground.DhDz, false, 0f, false, state.DashCooldownLeft);
            ApplyTransform(1f, snapRotation: true);
        }

        /// <summary>Nowy model z aktualnych ustawień — stan (pozycja, prędkość) zostaje.</summary>
        void RebuildModel()
        {
            var settings = Motion.Clone();
            settings.trackHalfWidth = Mathf.Max(0f, terrain.Surface.TrackHalfWidth - edgeMargin);
            model = new PlayerMotionModel(terrain.Field, settings, BoostFactory.Create(BoostKind, Boost, Progression, terrain.Field.TrackEnd));
        }

        void OnTuningChanged()
        {
            if (model != null && terrain != null) RebuildModel();
        }

        void Start()
        {
            if (obstacles == null) obstacles = FindFirstObjectByType<ObstacleSpawner>();
            if (model != null) return;
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            if (terrain == null)
            {
                Debug.LogError($"{nameof(PlayerController)}: no {nameof(TerrainGenerator)} in scene.", this);
                enabled = false;
                return;
            }
            Initialize(terrain);
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
        }

        void OnTerrainGenerated(TerrainGenerator _) => Restart();

        void FixedUpdate()
        {
            if (model == null || IsFrozen) return;
            previous = state;
            if (IsCrashed || IsFrozen) return; // rozbity statek stoi; w finale statkiem steruje FinaleDirector
            if (IsHeld)
            {
                input.Read(); // kliknięcia z ekranu startowego nie przechodzą do jazdy
                return;
            }

            // zdarzenia (teleport, nurkowanie) przed krokiem: po teleporcie odcinek zderzenia i interpolacja zaczynają się
            // w miejscu docelowym — statek przeskakuje natychmiast, przeszkody po drodze nie mają znaczenia
            var frameInput = input.Read();
            state = model.ApplyEvents(state, frameInput);
            if (state.X != previous.X)
            {
                var before = previous;
                previous = state;
                Teleported?.Invoke(before, state);
            }
            state = model.Step(state, frameInput.WithoutEvents(), Time.fixedDeltaTime);
            SimulationTime += Time.fixedDeltaTime;
            CheckObstacles();
        }

        void CheckObstacles()
        {
            var field = obstacles != null ? obstacles.Field : null;
            if (field == null || Invincible) return;

            var o = Obstacles;
            var sweep = new ShipSweep(previous.X, previous.Z, state.X, state.Z,
                state.Y + o.shipClearance, o.shipHeight, o.shipDepth, SimulationTime, o.shipRadius);
            int hit = field.FirstHit(sweep);
            if (hit < 0) return;

            IsCrashed = true;
            state = previous; // zatrzymujemy statek przed przeszkodą
            Crashed?.Invoke(field[hit]);
        }

        void Update()
        {
            // kliknięcia wykrywane co klatkę i buforowane do najbliższego kroku fizyki
            input.Poll();
            if (model == null || IsFrozen) return;
            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            ApplyTransform(alpha, snapRotation: false);
        }

        void ApplyTransform(float alpha, bool snapRotation)
        {
            var from = new Vector3(previous.X, previous.Y, previous.Z);
            var to = new Vector3(state.X, state.Y, state.Z);
            transform.position = Vector3.Lerp(from, to, alpha);

            // tylko obrót w poziomie (lekko w stronę ruchu bocznego); pochylenie dziobu z limitem robi ShipVisual
            var heading = new Vector3(state.VX * yawInfluence, 0f, state.VZ);
            if (heading.sqrMagnitude < 1e-6f) return;
            var target = Quaternion.LookRotation(heading, Vector3.up);
            transform.rotation = snapRotation
                ? target
                : Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
        }

        void OnGUI()
        {
            if (!showDebug || model == null || IsFrozen) return;
            GUI.color = Color.black;
            if (IsCrashed)
            {
                GUI.color = Color.red;
                GUI.Label(new Rect(10, 10, 500, 40), $"ROZBITY!  Dystans: {state.Z:F0} m");
                return;
            }
            string dash = state.DashCooldownLeft > 0f ? $"dash za {state.DashCooldownLeft:F1} s" : "dash gotowy";
            GUI.Label(new Rect(10, 10, 500, 80),
                $"Prędkość: {state.Speed:F1} m/s   Wysokość: {state.Y:F1} m\n" +
                $"Dystans: {state.Z:F0} / {terrain.Field.TrackEnd:F0} m   {(state.Airborne ? (state.Diving ? "NURKOWANIE" : "W POWIETRZU") : "na ziemi")}   {dash}" +
                (Invincible ? "\nNIEŚMIERTELNOŚĆ (kod K)" : ""));
        }
    }
}
