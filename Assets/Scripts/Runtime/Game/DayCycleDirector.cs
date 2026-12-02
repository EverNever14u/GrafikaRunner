using System;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Humble Object cyklu noc → wschód słońca (<see cref="DayCycleModel"/>): ustawia słońce (kąt, kolor, jasność),
    /// światło otoczenia, mgłę liniową (ukrywa krawędź świata), niebo (kopia materiału skyboxa) i gwiazdy.
    /// Czas = czas przejazdu (na ekranie startowym jest noc). W finale niebem steruje <see cref="FinaleDirector"/>.
    /// </summary>
    public class DayCycleDirector : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] Light sun;
        [Tooltip("Światło księżyca (puste = tworzone w locie, bez cieni).")]
        [SerializeField] Light moon;
        [SerializeField] Camera targetCamera;
        [Tooltip("Materiał gwiazd (shader ToTheStars/Unfogged). Puste = tworzony w locie.")]
        [SerializeField] Material starsMaterial;
        [Tooltip("Materiał nieba (shader ToTheStars/Sky). Puste = tworzony w locie.")]
        [SerializeField] Material skyMaterial;

        public const string SkyShaderName = "ToTheStars/Sky";

        [NonSerialized] readonly VisualSettings fallback = new VisualSettings();
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int ZenithId = Shader.PropertyToID("_ZenithColor");
        static readonly int HorizonId = Shader.PropertyToID("_HorizonColor");
        static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        static readonly int SunDirectionId = Shader.PropertyToID("_SunDirection");
        static readonly int SunSizeId = Shader.PropertyToID("_SunSize");
        static readonly int HaloSizeId = Shader.PropertyToID("_HaloSize");
        static readonly int HaloStrengthId = Shader.PropertyToID("_HaloStrength");

        TuningBinding tuning;
        Material skyInstance;
        StarDome stars;
        bool createdMoon;

        public VisualSettings Settings => tuning?.Current != null ? tuning.Current.Visuals : fallback;
        public StarDome Stars => stars;
        /// <summary>Materiał nieba w użyciu (kopia — asset zostaje nietknięty).</summary>
        public Material Sky => skyInstance;
        /// <summary>Czas cyklu (czas przejazdu); można nadpisać w testach.</summary>
        public float? TimeOverride { get; set; }

        void Awake() => tuning = new TuningBinding(ApplyStreaming);

        void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (targetCamera == null) targetCamera = Camera.main;
            if (sun == null) sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }

            skyInstance = CreateSky();
            if (skyInstance != null) RenderSettings.skybox = skyInstance;
            if (moon == null)
            {
                moon = new GameObject("Moon").AddComponent<Light>();
                createdMoon = true;
                moon.type = LightType.Directional;
                moon.shadows = LightShadows.None;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            // mgła liniowa Unity w kolorze horyzontu nieba — dalekie obiekty rozpływają się w niebie
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            stars = StarDome.Ensure(targetCamera, starsMaterial);
            Apply(CurrentTime);
            ApplyStreaming();
        }

        /// <summary>Zasięg mgły dla terenu i przeszkód — budują się do niego + własny dodatek z inspektora (Extra Distance Beyond Fog).</summary>
        void ApplyStreaming()
        {
            float distance = FogModel.VisibleDistance(Settings);
            var terrain = FindFirstObjectByType<ToTheStars.Runtime.Terrain.TerrainGenerator>();
            if (terrain != null) terrain.SetFogDistance(distance);
            var obstacles = FindFirstObjectByType<ToTheStars.Runtime.Obstacles.ObstacleSpawner>();
            if (obstacles != null) obstacles.SetFogDistance(distance);
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (skyInstance != null) Destroy(skyInstance);
            if (createdMoon && moon != null) Destroy(moon.gameObject);
        }

        Material CreateSky()
        {
            if (skyMaterial != null) return new Material(skyMaterial);
            var shader = Shader.Find(SkyShaderName);
            if (shader != null) return new Material(shader) { name = "Sky (runtime)" };
            return RenderSettings.skybox != null ? new Material(RenderSettings.skybox) : null;
        }

        float CurrentTime => TimeOverride ?? (player != null ? player.SimulationTime : 0f);

        void Update()
        {
            if (player != null && player.IsFrozen) return; // finał przejął niebo
            Apply(CurrentTime);
        }

        public void Apply(float t)
        {
            var s = Settings;
            var day = new DayCycleModel(s);
            if (sun != null)
            {
                sun.transform.rotation = day.SunRotation(t);
                sun.color = day.SunColor(t);
                sun.intensity = day.SunIntensity(t);
            }
            if (moon != null)
            {
                moon.transform.rotation = day.MoonRotation;
                moon.color = s.moonColor;
                moon.intensity = day.MoonIntensity(t);
                moon.enabled = moon.intensity > 0.001f;
            }
            RenderSettings.ambientLight = day.Ambient(t);
            RenderSettings.fogColor = day.FogColor(t);
            RenderSettings.fogStartDistance = s.fogStart;
            RenderSettings.fogEndDistance = s.fogEnd;
            if (skyInstance != null)
            {
                skyInstance.SetColor(ZenithId, day.SkyZenith(t));
                skyInstance.SetColor(HorizonId, day.SkyHorizon(t));
                skyInstance.SetColor(SunColorId, day.SunDiscColor(t));
                Vector3 towardsSun = -(day.SunRotation(t) * Vector3.forward);
                skyInstance.SetVector(SunDirectionId, towardsSun);
                skyInstance.SetFloat(SunSizeId, s.sunDiscSize);
                skyInstance.SetFloat(HaloSizeId, s.sunHaloSize);
                skyInstance.SetFloat(HaloStrengthId, s.sunHaloStrength);
                skyInstance.SetFloat(ExposureId, 1f);
            }
            if (stars != null) stars.SetAlpha(day.StarsAlpha(t));
        }
    }
}
