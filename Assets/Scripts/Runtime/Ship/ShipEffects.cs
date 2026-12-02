using System;
using ToTheStars.Core.Game;
using ToTheStars.Core.Ship;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.Ship
{
    /// <summary>
    /// Efekty statku: pył piasku spod statku (więcej przy większej prędkości, znika wysoko w powietrzu) i smugi silników.
    /// Przy teleporcie smugi są czyszczone (inaczej rysowałyby linię przez pół ekranu).
    /// Obiekty efektów to zwykłe dzieci statku w scenie (Dust, EngineTrail_L/R) — domyślne tworzy <see cref="BuildDefault"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class ShipEffects : MonoBehaviour
    {
        [SerializeField] ParticleSystem dust;
        [SerializeField] TrailRenderer[] trails = new TrailRenderer[0];
        [SerializeField] TerrainGenerator terrain;
        [Header("Kolor pyłu = oświetlony piasek")]
        [Tooltip("Materiał piasku (kolor bazowy). Puste = kolor poniżej.")]
        [SerializeField] Material sandMaterial;
        [SerializeField] Color sandColor = new Color(0.81f, 0.55f, 0.26f);
        [Tooltip("Przezroczystość pyłu: najgęstsze / najrzadsze cząsteczki.")]
        [SerializeField, Range(0f, 1f)] float dustAlphaMax = 0.55f;
        [SerializeField, Range(0f, 1f)] float dustAlphaMin = 0.35f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [NonSerialized] readonly VisualSettings fallback = new VisualSettings();
        readonly System.Collections.Generic.List<DustModel.Light> lightBuffer = new System.Collections.Generic.List<DustModel.Light>();
        Light[] sceneLights = new Light[0];
        float nextLightScan;
        TuningBinding tuning;
        PlayerController player;
        float previousX;
        bool hasPrevious;

        public VisualSettings Settings => tuning?.Current != null ? tuning.Current.Visuals : fallback;
        public ParticleSystem Dust => dust;
        public TrailRenderer[] Trails => trails;
        public float CurrentDustRate { get; private set; }
        /// <summary>Kolor nowych cząsteczek pyłu: piasek oświetlony bieżącym światłem sceny (<see cref="DustModel"/>).</summary>
        public Color CurrentDustColor { get; private set; } = new Color(0.81f, 0.55f, 0.26f);

        void Awake()
        {
            tuning = new TuningBinding(() => { });
            player = GetComponent<PlayerController>();
        }

        void Start()
        {
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            ClearTrails(); // punkty z edytora / poprzedniej pozycji rysowałyby linię przez ekran
        }

        void OnDestroy() => tuning?.Dispose();

        void ClearTrails()
        {
            foreach (var t in trails) if (t != null) t.Clear();
        }

        void LateUpdate()
        {
            if (player == null || !player.IsReady) return;
            var s = player.State;

            // teleport → czyścimy smugi
            if (player.IsHeld || (hasPrevious && ShipEffectsModel.IsTeleport(previousX, s.X, Mathf.Max(Time.deltaTime, 1e-3f), 60f)))
                ClearTrails();
            previousX = s.X;
            hasPrevious = true;

            // pył: na ziemi i nisko nad nią; nie w finale ani na ekranie startowym
            float height = terrain != null && terrain.Field != null ? s.Y - terrain.Field.Height(s.X, s.Z) : 0f;
            bool active = !player.IsFrozen && !player.IsHeld && !player.IsCrashed;
            CurrentDustRate = active ? ShipEffectsModel.DustRate(s.ForwardSpeed, height, Settings) : 0f;
            if (dust != null)
            {
                var emission = dust.emission;
                emission.rateOverTime = CurrentDustRate;
                if (terrain != null && terrain.Field != null)
                    dust.transform.position = new Vector3(transform.position.x, terrain.Field.Height(s.X, s.Z) + 0.15f,
                        transform.position.z - 0.6f);
            }

            foreach (var t in trails) if (t != null) t.emitting = !player.IsHeld && !player.IsCrashed;

            UpdateDustColor();
        }

        /// <summary>Pył w kolorze piasku oświetlonego tak jak teren: otoczenie + światła kierunkowe (słońce, księżyc).</summary>
        void UpdateDustColor()
        {
            // światła sceny skanujemy co jakiś czas (księżyc powstaje w locie)
            if (Time.unscaledTime >= nextLightScan)
            {
                sceneLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                nextLightScan = Time.unscaledTime + 0.5f;
            }
            lightBuffer.Clear();
            foreach (var l in sceneLights)
                if (l != null && l.isActiveAndEnabled && l.type == LightType.Directional)
                    lightBuffer.Add(new DustModel.Light(l.color, l.intensity, l.transform.forward));

            Color sand = sandMaterial != null && sandMaterial.HasProperty(BaseColorId) ? sandMaterial.GetColor(BaseColorId) : sandColor;
            Color lit = DustModel.LitColor(sand, RenderSettings.ambientLight, lightBuffer);
            CurrentDustColor = lit;
            if (dust == null) return;
            var main = dust.main;
            Color thin = lit * 0.88f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(thin.r, thin.g, thin.b, dustAlphaMin), new Color(lit.r, lit.g, lit.b, dustAlphaMax));
        }

        /// <summary>Tworzy domyślne efekty jako dzieci statku: pył (Dust) i smugi silników przy dyszach modelu.</summary>
        public void BuildDefault(Transform shipModel, Material dustMaterial, Material trailMaterial)
        {
            var dustGo = new GameObject("Dust");
            dustGo.transform.SetParent(transform, false);
            dust = dustGo.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.68f, 0.45f, 0.55f), new Color(0.75f, 0.58f, 0.38f, 0.35f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f;
            main.maxParticles = 400;
            var emission = dust.emission;
            emission.rateOverTime = 0f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.6f;
            shape.rotation = new Vector3(-160f, 0f, 0f); // do tyłu i lekko w górę
            var size = dust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            var color = dust.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var psRenderer = dustGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = dustMaterial;
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dust.Play();

            var nozzles = ShipMeshBuilder.Build(1f).EngineNozzles;
            trails = new TrailRenderer[nozzles.Length];
            for (int i = 0; i < nozzles.Length; i++)
            {
                var trailGo = new GameObject(nozzles.Length == 2 ? (i == 0 ? "EngineTrail_L" : "EngineTrail_R") : $"EngineTrail_{i}");
                trailGo.transform.SetParent(shipModel, false);
                trailGo.transform.localPosition = nozzles[i];
                var trail = trailGo.AddComponent<TrailRenderer>();
                trail.time = 0.22f;
                trail.minVertexDistance = 0.2f;
                trail.widthCurve = AnimationCurve.Linear(0f, 0.32f, 1f, 0f);
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(0.55f, 0.95f, 1f), 0f), new GradientColorKey(new Color(0.2f, 0.5f, 1f), 1f) },
                    new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = g;
                trail.sharedMaterial = trailMaterial;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trails[i] = trail;
            }
        }
    }
}
