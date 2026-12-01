using ToTheStars.Core.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.Player
{
    /// <summary>
    /// Humble Object: cała logika ruchu jest w <see cref="PlayerMotionModel"/>.
    /// Ten komponent tylko czyta wejście, wywołuje model w FixedUpdate i ustawia transform
    /// (z interpolacją między krokami fizyki, żeby ruch był płynny przy każdym FPS).
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] TerrainGenerator terrain;
        [SerializeField] MotionSettings motion = new MotionSettings();
        [Tooltip("Strategia boostu — wymienna bez zmian w modelu ruchu.")]
        [SerializeField] BoostType boostType = BoostType.Continuous;
        [SerializeField] BoostSettings boost = new BoostSettings();
        [SerializeField] float startZ = 5f;
        [Tooltip("Odstęp od krawędzi pasa trasy, żeby model gracza nie wjeżdżał w skarpę.")]
        [SerializeField] float edgeMargin = 1f;
        [SerializeField] float rotationSharpness = 12f;
        [SerializeField] bool showDebug = true;

        IPlayerInputSource input = new DevicePlayerInput();
        PlayerMotionModel model;
        PlayerState state;
        PlayerState previous;

        public PlayerState State => state;
        public bool IsReady => model != null;

        public void SetInputSource(IPlayerInputSource source) => input = source;

        public void Initialize(TerrainGenerator generator)
        {
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
            terrain = generator;
            terrain.Generated += OnTerrainGenerated;
            Restart();
        }

        public void Restart()
        {
            var settings = motion.Clone();
            settings.trackHalfWidth = Mathf.Max(0f, terrain.Surface.TrackHalfWidth - edgeMargin);
            model = new PlayerMotionModel(terrain.Field, settings, BoostFactory.Create(boostType, boost));
            state = previous = model.CreateStartState(startZ);
            ApplyTransform(1f, snapRotation: true);
        }

        void Start()
        {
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
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
        }

        void OnTerrainGenerated(TerrainGenerator _) => Restart();

        void FixedUpdate()
        {
            if (model == null) return;
            previous = state;
            state = model.Step(state, input.Read(), Time.fixedDeltaTime);
        }

        void Update()
        {
            if (model == null) return;
            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            ApplyTransform(alpha, snapRotation: false);
        }

        void ApplyTransform(float alpha, bool snapRotation)
        {
            var from = new Vector3(previous.X, previous.Y, previous.Z);
            var to = new Vector3(state.X, state.Y, state.Z);
            transform.position = Vector3.Lerp(from, to, alpha);

            var velocity = new Vector3(state.VX, state.VY, state.VZ);
            if (velocity.sqrMagnitude < 1e-6f) return;
            var target = Quaternion.LookRotation(velocity, Vector3.up);
            transform.rotation = snapRotation
                ? target
                : Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
        }

        void OnGUI()
        {
            if (!showDebug || model == null) return;
            GUI.color = Color.black;
            GUI.Label(new Rect(10, 10, 400, 80),
                $"Prędkość: {state.Speed:F1} m/s   Wysokość: {state.Y:F1} m\n" +
                $"Dystans: {state.Z:F0} / {terrain.Field.TrackEnd:F0} m   {(state.Airborne ? "W POWIETRZU" : "na ziemi")}");
        }
    }
}
