using ToTheStars.Core.Player;
using ToTheStars.Runtime.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime.Ship
{
    /// <summary>
    /// Efekt teleportu: w miejscu startu zostaje turkusowy „odcisk” statku (shader hologramu), który szybko się rozpływa
    /// i rozpada na iskry; wzdłuż skoku przelatuje smuga cząsteczek, a w miejscu docelowym iskry zbiegają się do statku.
    /// Iskry to zwykły obiekt w scenie (PlayerShip → TeleportSparks), dokładany przez Tools → To The Stars → Setup Visuals
    /// (<see cref="BuildDefault"/>). Matematyka: <see cref="TeleportFx"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class TeleportEffect : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] ParticleSystem sparks;
        [Tooltip("Materiał odcisku statku (shader ToTheStars/Hologram). Puste = tworzony w locie.")]
        [SerializeField] Material afterimageMaterial;
        [Tooltip("Kolor efektu (HDR — łapie bloom).")]
        [SerializeField, ColorUsage(true, true)] Color color = new Color(0.6f, 2.2f, 2.6f, 1f);
        [SerializeField, Range(0f, 1f)] float afterimageStartAlpha = 0.45f;
        [SerializeField, Min(0.05f)] float afterimageDuration = 0.35f;
        [SerializeField, Min(0.05f)] float sparkLifetime = 0.35f;
        [SerializeField, Min(0)] int departureSparks = 45;
        [SerializeField, Min(0)] int arrivalSparks = 35;
        [Tooltip("Smuga cząsteczek wzdłuż skoku (wyłączone = iskry tylko w miejscu startu i celu).")]
        [SerializeField] bool showStreak = true;
        [Tooltip("Znikający odcisk statku w miejscu startu.")]
        [SerializeField] bool showAfterimage = true;
        [Tooltip("Odstęp cząsteczek smugi wzdłuż skoku [m].")]
        [SerializeField, Min(0.05f)] float streakSpacing = 0.3f;

        PlayerController player;
        MeshFilter shipFilter;
        Transform afterimage;
        MeshFilter afterimageFilter;
        MeshRenderer afterimageRenderer;
        Material afterimageInstance;
        float afterimageAge = float.PositiveInfinity;
        Vector3 afterimageBaseScale = Vector3.one;
        int seed;

        public ParticleSystem Sparks => sparks;
        public Transform Afterimage => afterimage;
        public bool AfterimageVisible => afterimageRenderer != null && afterimageRenderer.enabled;
        public float AfterimageAlpha { get; private set; }
        public bool ShowStreak { get => showStreak; set => showStreak = value; }
        public bool ShowAfterimage { get => showAfterimage; set => showAfterimage = value; }

        void Awake()
        {
            player = GetComponent<PlayerController>();
            var go = new GameObject("TeleportAfterimage");
            afterimage = go.transform;
            afterimageFilter = go.AddComponent<MeshFilter>();
            afterimageRenderer = go.AddComponent<MeshRenderer>();
            afterimageRenderer.shadowCastingMode = ShadowCastingMode.Off;
            afterimageRenderer.receiveShadows = false;
            afterimageRenderer.enabled = false;
        }

        void OnEnable() { if (player != null) player.Teleported += OnTeleported; }
        void OnDisable() { if (player != null) player.Teleported -= OnTeleported; }

        void OnDestroy()
        {
            if (afterimage != null) Destroy(afterimage.gameObject);
            if (afterimageInstance != null) Destroy(afterimageInstance);
        }

        void OnTeleported(PlayerState from, PlayerState to)
        {
            if (shipFilter == null)
            {
                var visual = GetComponentInChildren<ShipVisual>();
                if (visual != null) shipFilter = visual.GetComponent<MeshFilter>();
            }
            Transform source = shipFilter != null ? shipFilter.transform : transform;

            // model jeszcze stoi w miejscu startu (krok fizyki przed ruchem modelu); cel = to samo przesunięcie co w stanie
            Vector3 departure = source.position;
            Vector3 arrival = departure + new Vector3(to.X - from.X, to.Y - from.Y, to.Z - from.Z);

            if (showAfterimage) PlaceAfterimage(source);
            EmitSparks(departure, arrival);
        }

        void PlaceAfterimage(Transform source)
        {
            var mesh = shipFilter != null ? shipFilter.sharedMesh : null;
            if (mesh == null) return;
            if (afterimageInstance == null) afterimageInstance = CreateMaterial();
            if (afterimageFilter.sharedMesh != mesh)
            {
                afterimageFilter.sharedMesh = mesh;
                var materials = new Material[Mathf.Max(1, mesh.subMeshCount)];
                for (int i = 0; i < materials.Length; i++) materials[i] = afterimageInstance;
                afterimageRenderer.sharedMaterials = materials;
            }
            afterimage.SetPositionAndRotation(source.position, source.rotation);
            afterimageBaseScale = source.lossyScale;
            afterimageAge = 0f;
            ApplyAfterimage();
        }

        void EmitSparks(Vector3 departure, Vector3 arrival)
        {
            if (sparks == null) return;
            seed++;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false, startLifetime = sparkLifetime };

            foreach (var s in TeleportFx.Sparks(departure, departureSparks, 1.4f, sparkLifetime, seed * 31 + 1, inward: false))
                Emit(ref p, s.Position, s.Velocity, 0.22f);
            if (showStreak)
                foreach (var point in TeleportFx.StreakPoints(departure, arrival, streakSpacing))
                    Emit(ref p, point, Vector3.zero, 0.16f);
            foreach (var s in TeleportFx.Sparks(arrival, arrivalSparks, 2.2f, sparkLifetime, seed * 31 + 2, inward: true))
                Emit(ref p, s.Position, s.Velocity, 0.2f);
        }

        void Emit(ref ParticleSystem.EmitParams p, Vector3 position, Vector3 velocity, float size)
        {
            p.position = position;
            p.velocity = velocity;
            p.startSize = size;
            p.startColor = color;
            sparks.Emit(p, 1);
        }

        void Update()
        {
            if (!float.IsPositiveInfinity(afterimageAge)) afterimageAge += Time.deltaTime;
            ApplyAfterimage();
        }

        void ApplyAfterimage()
        {
            AfterimageAlpha = TeleportFx.AfterimageAlpha(afterimageAge, afterimageDuration, afterimageStartAlpha);
            bool visible = AfterimageAlpha > 0.003f && afterimageFilter.sharedMesh != null;
            afterimageRenderer.enabled = visible;
            if (!visible) return;
            afterimage.localScale = afterimageBaseScale * TeleportFx.AfterimageScale(afterimageAge, afterimageDuration);
            var c = new Color(0.35f, 0.95f, 1f, AfterimageAlpha);
            afterimageInstance.SetColor(BaseColorId, c);
            afterimageInstance.color = c;
        }

        Material CreateMaterial()
        {
            if (afterimageMaterial != null) return new Material(afterimageMaterial) { name = "TeleportAfterimage (instance)" };
            var shader = Shader.Find("ToTheStars/Hologram");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Universal Render Pipeline/Unlit");
            return new Material(shader) { name = "TeleportAfterimage (runtime)" };
        }

        /// <summary>
        /// Tworzy iskry teleportu jako dziecko statku (TeleportSparks): system cząsteczek w przestrzeni świata bez własnej
        /// emisji (cząsteczki wysyła efekt), maleją i gasną z czasem. Używane przez Setup Visuals (i w testach).
        /// </summary>
        public void BuildDefault(Material sparkMaterial, Material hologramMaterial)
        {
            afterimageMaterial = hologramMaterial;
            var go = new GameObject("TeleportSparks");
            go.transform.SetParent(transform, false);
            sparks = go.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = sparkLifetime;
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.gravityModifier = 0f;
            var emission = sparks.emission;
            emission.rateOverTime = 0f;
            var shape = sparks.shape;
            shape.enabled = false;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var colorOverLife = sparks.colorOverLifetime;
            colorOverLife.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = fade;
            var psRenderer = go.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = sparkMaterial != null ? sparkMaterial : FallbackSparkMaterial();
            psRenderer.shadowCastingMode = ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;
            sparks.Play();
        }

        static Material FallbackSparkMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            return new Material(shader) { name = "TeleportSparks (runtime)" };
        }
    }
}
