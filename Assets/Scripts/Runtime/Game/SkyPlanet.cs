using System;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Config;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Obca planeta z pierścieniem na niebie: trzyma stałą odległość i kierunek względem kamery (nie da się do niej dojechać),
    /// shadery bez mgły (ToTheStars/Planet, ToTheStars/Unfogged).
    /// </summary>
    public class SkyPlanet : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;
        [SerializeField] Material planetMaterial;
        [SerializeField] Material ringMaterial;

        [NonSerialized] readonly VisualSettings fallback = new VisualSettings();
        TuningBinding tuning;
        Transform planet;
        Material planetInstance, ringInstance;
        float builtRadius = -1f;

        public VisualSettings Settings => tuning?.Current != null ? tuning.Current.Visuals : fallback;
        public Transform Planet => planet;

        void Awake() => tuning = new TuningBinding(() => { });

        void Start()
        {
            if (targetCamera == null) targetCamera = Camera.main;
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (planet != null) Destroy(planet.gameObject);
            if (planetInstance != null) Destroy(planetInstance);
            if (ringInstance != null) Destroy(ringInstance);
        }

        void LateUpdate()
        {
            var s = Settings;
            if (!s.planetEnabled || targetCamera == null)
            {
                if (planet != null) planet.gameObject.SetActive(false);
                return;
            }
            if (planet == null || !Mathf.Approximately(builtRadius, s.planetRadius)) Build(s);
            planet.gameObject.SetActive(true);

            var direction = Quaternion.Euler(-s.planetElevation, s.planetAzimuth, 0f) * Vector3.forward;
            planet.position = targetCamera.transform.position + direction * s.planetDistance;
            planetInstance.SetColor("_BaseColor", s.planetColor);
            ringInstance.SetColor("_BaseColor", s.planetRingColor);
        }

        void Build(VisualSettings s)
        {
            if (planet != null) Destroy(planet.gameObject);
            builtRadius = s.planetRadius;

            planet = new GameObject("SkyPlanet").transform;
            planetInstance ??= planetMaterial != null ? new Material(planetMaterial) : new Material(Shader.Find("ToTheStars/Planet"));
            ringInstance ??= ringMaterial != null ? new Material(ringMaterial) : StarDome.CreateMaterial();

            Part("Body", PlanetMeshBuilder.Build(s.planetRadius, 10, 16), planetInstance, Quaternion.identity);
            Part("Ring", PlanetMeshBuilder.Ring(s.planetRadius * 1.35f, s.planetRadius * 2.1f, 40), ringInstance,
                Quaternion.Euler(18f, 0f, -12f));
        }

        void Part(string partName, Core.Terrain.MeshData data, Material material, Quaternion rotation)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(planet, false);
            go.transform.localRotation = rotation;
            go.AddComponent<MeshFilter>().sharedMesh = MeshDataConverter.ToMesh(data, partName);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
