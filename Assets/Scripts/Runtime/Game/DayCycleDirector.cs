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

        [NonSerialized] readonly VisualSettings fallback = new VisualSettings();
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");

        TuningBinding tuning;
        Material skyInstance;
        StarDome stars;
        bool createdMoon;

        public VisualSettings Settings => tuning?.Current != null ? tuning.Current.Visuals : fallback;
        public StarDome Stars => stars;
        /// <summary>Czas cyklu (czas przejazdu); można nadpisać w testach.</summary>
        public float? TimeOverride { get; set; }

        void Awake() => tuning = new TuningBinding(() => { });

        void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (targetCamera == null) targetCamera = Camera.main;
            if (sun == null) sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }

            if (RenderSettings.skybox != null)
            {
                skyInstance = new Material(RenderSettings.skybox);
                RenderSettings.skybox = skyInstance;
            }
            if (moon == null)
            {
                moon = new GameObject("Moon").AddComponent<Light>();
                createdMoon = true;
                moon.type = LightType.Directional;
                moon.shadows = LightShadows.None;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            stars = StarDome.Ensure(targetCamera, starsMaterial);
            Apply(CurrentTime);
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (skyInstance != null) Destroy(skyInstance);
            if (createdMoon && moon != null) Destroy(moon.gameObject);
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
                if (skyInstance.HasProperty(ExposureId)) skyInstance.SetFloat(ExposureId, day.SkyExposure(t));
                if (skyInstance.HasProperty(AtmosphereId)) skyInstance.SetFloat(AtmosphereId, day.Atmosphere(t));
            }
            if (stars != null) stars.SetAlpha(day.StarsAlpha(t));
        }
    }
}
