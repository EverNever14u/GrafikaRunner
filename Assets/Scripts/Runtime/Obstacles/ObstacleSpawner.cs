using System;
using System.Collections.Generic;
using ToTheStars.Core.Obstacles;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.Obstacles
{
    /// <summary>
    /// Cienka warstwa Unity nad <see cref="ObstacleLayoutGenerator"/> / <see cref="ObstacleField"/>: po każdym wygenerowaniu
    /// terenu układa przeszkody (sekcje tematyczne: skały, ściany, drony, crawlery) i pokazuje ich modele.
    /// Z celem streamingu (gracz) istnieją tylko obiekty w oknie wokół niego, a obiekty są ponownie używane (pule).
    /// Drony i crawlery poruszają się wg czasu symulacji gracza; zderzenia liczą się na danych (<see cref="Field"/>).
    /// </summary>
    public class ObstacleSpawner : MonoBehaviour
    {
        [SerializeField] TerrainGenerator terrain;
        [SerializeField] PlayerController clockSource;

        [Header("Modele")]
        [Tooltip("Prefaby wariantów skał (model o promieniu 1 i wysokości 1, spód na y = 0).")]
        [SerializeField] GameObject[] rockPrefabs = new GameObject[0];
        [SerializeField] GameObject dronePrefab;
        [SerializeField] GameObject crawlerPrefab;
        [Tooltip("Cień drona na piasku (płaski krąg o promieniu 1).")]
        [SerializeField] GameObject shadowPrefab;
        [SerializeField] Material fallbackMaterial;

        [Header("Streaming")]
        [Tooltip("Gracz. Puste = wszystkie przeszkody jako obiekty.")]
        [SerializeField] Transform streamTarget;
        [Tooltip("Ile metrów dalej niż koniec mgły pokazywać przeszkody przed graczem. 0 = dokładnie tak daleko, jak widać " +
                 "we mgle (dalej i tak wszystko ma kolor nieba). Zasięg mgły ustawia DayCycleDirector z presetu.")]
        [SerializeField, Min(0f)] float extraDistanceBeyondFog = 0f;
        [SerializeField] float keepBehind = 40f;

        [NonSerialized] float fogDistance = 450f;

        [NonSerialized] readonly ObstacleSettings fallbackRocks = new ObstacleSettings();
        [NonSerialized] readonly EncounterSettings fallbackEncounters = new EncounterSettings();

        TuningBinding tuning;
        Transform rocksRoot, dronesRoot, crawlersRoot, poolRoot;
        string spawnedSnapshot;
        ObstacleLayout overrideLayout;
        Streamed<RockSpec> rocks;
        Streamed<DroneSpec> drones;
        Streamed<CrawlerSpec> crawlers;
        readonly Dictionary<string, Stack<GameObject>> pools = new Dictionary<string, Stack<GameObject>>();
        readonly Dictionary<string, Mesh> fallbackMeshes = new Dictionary<string, Mesh>();
        readonly Dictionary<int, GameObject> shadows = new Dictionary<int, GameObject>();
        Material[] fallbackEnemyMaterials;

        public ObstacleLayout Layout { get; private set; }
        public ObstacleField Field { get; private set; }
        public ObstacleSettings Settings => tuning?.Current != null ? tuning.Current.Obstacles : fallbackRocks;
        public EncounterSettings Encounters => tuning?.Current != null ? tuning.Current.Encounters : fallbackEncounters;
        /// <summary>Grawitacja modelu ruchu — do przewidywania skoków (drony na torze lotu).</summary>
        float Gravity => tuning?.Current != null ? tuning.Current.Motion.gravity : 20f;

        /// <summary>Rodzic aktywnych (widocznych) obiektów skał.</summary>
        public Transform RocksRoot => rocksRoot;
        public Transform DronesRoot => dronesRoot;
        public Transform CrawlersRoot => crawlersRoot;
        /// <summary>Liczba aktywnych obiektów przeszkód (skały + drony + crawlery).</summary>
        public int SpawnedCount => (rocks?.ActiveCount ?? 0) + (drones?.ActiveCount ?? 0) + (crawlers?.ActiveCount ?? 0);
        /// <summary>Ile obiektów przeszkód utworzono łącznie (z pulą rośnie tylko do rozmiaru okna).</summary>
        public int CreatedObjectCount { get; private set; }
        /// <summary>Wynikowy zasięg przeszkód przed graczem: zasięg mgły + <see cref="ExtraDistanceBeyondFog"/>.</summary>
        public float ViewDistanceAhead => Mathf.Max(10f, ToTheStars.Core.Game.FogModel.StreamingDistance(fogDistance, extraDistanceBeyondFog));
        public float ExtraDistanceBeyondFog
        {
            get => extraDistanceBeyondFog;
            set => extraDistanceBeyondFog = Mathf.Max(0f, value);
        }
        /// <summary>Zasięg mgły (jak daleko cokolwiek widać) — ustawia DayCycleDirector; bez niego (np. w testach) 450 m.</summary>
        public void SetFogDistance(float distance) => fogDistance = Mathf.Max(0f, distance);
        public float KeepBehind => keepBehind;
        public float CurrentTime => clockSource != null ? clockSource.VisualTime : Time.timeSinceLevelLoad;

        public event Action<ObstacleSpawner> Spawned;

        void Awake()
        {
            tuning = new TuningBinding(OnTuningChanged);
            rocksRoot = Child("Rocks");
            dronesRoot = Child("Drones");
            crawlersRoot = Child("Crawlers");
            poolRoot = Child("Pool");
        }

        Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        void Start()
        {
            if (clockSource == null) clockSource = FindFirstObjectByType<PlayerController>();
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            if (terrain != null && Field == null) Initialize(terrain);
        }

        public void Initialize(TerrainGenerator generator)
        {
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
            terrain = generator;
            terrain.Generated += OnTerrainGenerated;
            if (terrain.Field != null) Spawn();
        }

        public void SetStreamTarget(Transform target)
        {
            streamTarget = target;
            if (Field != null) UpdateVisible();
        }

        public void SetClock(PlayerController player) => clockSource = player;

        /// <summary>Tylko podane skały (testy, scenariusze).</summary>
        public void UseRocks(IReadOnlyList<RockSpec> rockList) =>
            UseLayout(rockList, new DroneSpec[0], new CrawlerSpec[0]);

        /// <summary>Podany układ zamiast losowego (testy, scenariusze).</summary>
        public void UseLayout(IReadOnlyList<RockSpec> rockList, IReadOnlyList<DroneSpec> droneList, IReadOnlyList<CrawlerSpec> crawlerList)
        {
            overrideLayout = new ObstacleLayout
            {
                Sections = new Section[0], Rocks = rockList, Walls = new WallSpec[0], Drones = droneList, Crawlers = crawlerList
            };
            Spawn();
        }

        void Update()
        {
            if (Field == null) return;
            if (streamTarget != null) UpdateVisible();
            AnimateMovers(CurrentTime);
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
            foreach (var m in fallbackMeshes.Values) if (m != null) Destroy(m);
            if (fallbackEnemyMaterials != null) foreach (var m in fallbackEnemyMaterials) if (m != null) Destroy(m);
        }

        void OnTerrainGenerated(TerrainGenerator _)
        {
            overrideLayout = null;
            Spawn();
        }

        void OnTuningChanged()
        {
            if (terrain == null || terrain.Field == null) return;
            string snapshot = JsonUtility.ToJson(Settings) + JsonUtility.ToJson(Encounters);
            if (snapshot != spawnedSnapshot) Spawn();
        }

        void Spawn()
        {
            var settings = Settings;
            var field = terrain.Field;
            Layout = overrideLayout ?? new ObstacleLayoutGenerator(settings, Encounters, field,
                settings.startClearance, terrain.FieldSettings.DuneZoneEnd, field.Seed, Gravity).Generate();
            Field = Layout.ToField();
            spawnedSnapshot = JsonUtility.ToJson(settings) + JsonUtility.ToJson(Encounters);

            rocks?.ReleaseAll();
            drones?.ReleaseAll();
            crawlers?.ReleaseAll();
            foreach (var s in shadows.Values) ReleaseObject("shadow", s);
            shadows.Clear();

            rocks = new Streamed<RockSpec>(this, Layout.Rocks, r => r.Z, AcquireRock, (i, go) => ReleaseObject(RockKey(go), go));
            drones = new Streamed<DroneSpec>(this, Layout.Drones, d => d.Z, AcquireDrone, ReleaseDrone);
            crawlers = new Streamed<CrawlerSpec>(this, Layout.Crawlers, c => c.Z, AcquireCrawler, (i, go) => ReleaseObject("crawler", go));

            UpdateVisible();
            AnimateMovers(CurrentTime);
            Spawned?.Invoke(this);
        }

        void UpdateVisible()
        {
            bool all = streamTarget == null;
            float z = all ? 0f : streamTarget.position.z;
            rocks.Update(all, z - keepBehind, z + ViewDistanceAhead);
            drones.Update(all, z - keepBehind, z + ViewDistanceAhead);
            crawlers.Update(all, z - keepBehind, z + ViewDistanceAhead);
        }

        // ---------- ruch dronów i crawlerów ----------

        void AnimateMovers(float time)
        {
            foreach (var (index, go) in drones.Active)
            {
                var d = Layout.Drones[index];
                float x = d.XAt(time);
                // dron z blokiem: model zaczyna się na spodzie bloku; sam dron (kula): model wyśrodkowany
                go.transform.position = new Vector3(x, HasColumn(d) ? d.BottomY(time) : d.YAt(time), d.Z);
                go.transform.rotation = Quaternion.Euler(0f, time * 90f, 0f); // powolny obrót — „żywy” dron
                if (shadows.TryGetValue(index, out var shadow))
                {
                    float ground = terrain.Surface.Height(x, d.Z);
                    shadow.transform.position = new Vector3(x, ground + 0.06f, d.Z);
                    float size = d.Radius * Encounters.drones.visualScale * 1.1f; // ostrzeżenie widoczne z daleka
                    shadow.transform.localScale = new Vector3(size, 1f, size);
                }
            }

            foreach (var (index, go) in crawlers.Active)
            {
                var c = Layout.Crawlers[index];
                float x = c.XAt(time);
                float velocity = c.XAt(time + 0.02f) - x;
                go.transform.position = new Vector3(x, c.BaseY, c.Z);
                go.transform.rotation = Quaternion.Euler(0f, velocity >= 0f ? 90f : -90f, 0f);
            }
        }

        // ---------- tworzenie / pula ----------

        GameObject AcquireRock(int index, RockSpec rock)
        {
            int variant = rockPrefabs != null && rockPrefabs.Length > 0 ? rock.Variant % rockPrefabs.Length : rock.Variant;
            var go = Take($"rock{variant}", () => CreateRock(variant), rocksRoot);
            go.name = $"Rock_{index}";
            go.transform.SetPositionAndRotation(new Vector3(rock.X, rock.BaseY, rock.Z), Quaternion.Euler(0f, rock.Yaw, 0f));
            // model nieregularny jest mniejszy niż elipsa zderzenia — powiększamy go, żeby nie było „niewidzialnych” krawędzi
            float visual = Settings.rockVisualScale;
            go.transform.localScale = new Vector3(rock.Radius * rock.VisualScaleX * visual, rock.Height * Mathf.Min(visual, 1.2f),
                rock.RadiusZ * visual);
            return go;
        }

        GameObject AcquireDrone(int index, DroneSpec drone)
        {
            var go = Take("drone", () => CreateEnemy(dronePrefab, "Drone", () => EnemyMeshBuilder.Drone(1f)), dronesRoot);
            go.name = $"Drone_{index}";
            // model w metrach budowany pod wymiary drona (blok i lina zależą od presetu) — skala 1
            go.GetComponent<MeshFilter>().sharedMesh = DroneMesh(drone);
            go.transform.localScale = Vector3.one;
            shadows[index] = Take("shadow", CreateShadow, dronesRoot);
            shadows[index].name = $"DroneShadow_{index}";
            return go;
        }

        void ReleaseDrone(int index, GameObject go)
        {
            ReleaseObject("drone", go);
            if (shadows.TryGetValue(index, out var shadow))
            {
                ReleaseObject("shadow", shadow);
                shadows.Remove(index);
            }
        }

        GameObject AcquireCrawler(int index, CrawlerSpec crawler)
        {
            var go = Take("crawler", () => CreateEnemy(crawlerPrefab, "Crawler",
                () => EnemyMeshBuilder.Crawler(1f, crawler.Height / crawler.Radius)), crawlersRoot);
            go.name = $"Crawler_{index}";
            go.transform.localScale = Vector3.one * crawler.Radius * Encounters.crawlers.visualScale;
            return go;
        }

        static bool HasColumn(DroneSpec d) => d.ColumnHeight > 2f * d.Radius + 1e-3f;

        /// <summary>Siatka drona dopasowana do jego strefy zderzenia (blok + lina + dron), współdzielona przez drony o tych samych wymiarach.</summary>
        Mesh DroneMesh(DroneSpec d)
        {
            var s = Encounters.drones;
            float visualRadius = d.Radius * s.visualScale;
            if (!HasColumn(d))
                return FallbackMesh($"drone_{visualRadius:F3}",
                    () => MeshDataConverter.ToMesh(EnemyMeshBuilder.Drone(visualRadius), "DroneMesh"));

            float cable = s.cableLength;
            float block = d.ColumnHeight - d.Radius - cable;
            if (block < 0.5f) { cable = 0f; block = d.ColumnHeight - d.Radius; }
            return FallbackMesh($"hauler_{d.Radius:F3}_{s.visualScale:F3}_{block:F3}_{cable:F3}",
                () => MeshDataConverter.ToMesh(EnemyMeshBuilder.HaulerDrone(d.Radius, s.visualScale, block, cable), "HaulerDroneMesh"));
        }

        GameObject Take(string key, Func<GameObject> create, Transform parent)
        {
            GameObject go;
            if (pools.TryGetValue(key, out var pool) && pool.Count > 0) go = pool.Pop();
            else
            {
                go = create();
                go.AddComponent<PoolKey>().Key = key;
                CreatedObjectCount++;
            }
            go.transform.SetParent(parent, false);
            go.SetActive(true);
            return go;
        }

        void ReleaseObject(string key, GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            go.transform.SetParent(poolRoot, false);
            if (!pools.TryGetValue(key, out var pool)) pools[key] = pool = new Stack<GameObject>();
            pool.Push(go);
        }

        static string RockKey(GameObject go) => go.TryGetComponent(out PoolKey k) ? k.Key : "rock0";

        GameObject CreateRock(int variant)
        {
            var prefab = rockPrefabs != null && rockPrefabs.Length > 0 ? rockPrefabs[variant] : null;
            if (prefab != null) return Instantiate(prefab);
            var go = new GameObject();
            go.AddComponent<MeshFilter>().sharedMesh = FallbackMesh($"rock{variant}",
                () => MeshDataConverter.ToMesh(RockMeshBuilder.Build(variant), $"Rock_{variant}"));
            var renderer = go.AddComponent<MeshRenderer>();
            if (fallbackMaterial != null) renderer.sharedMaterial = fallbackMaterial;
            return go;
        }

        GameObject CreateEnemy(GameObject prefab, string name, Func<Core.Terrain.MeshData[]> build)
        {
            if (prefab != null) return Instantiate(prefab);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = FallbackMesh(name, () => MeshDataConverter.ToMesh(build(), name));
            go.AddComponent<MeshRenderer>().sharedMaterials = FallbackEnemyMaterials();
            go.AddComponent<BlinkingLight>();
            return go;
        }

        GameObject CreateShadow()
        {
            if (shadowPrefab != null) return Instantiate(shadowPrefab);
            var go = new GameObject("DroneShadow");
            go.AddComponent<MeshFilter>().sharedMesh = FallbackMesh("shadow",
                () => MeshDataConverter.ToMesh(EnemyMeshBuilder.ShadowDisc(1f, 16), "DroneShadow"));
            go.AddComponent<MeshRenderer>();
            return go;
        }

        Mesh FallbackMesh(string key, Func<Mesh> create)
        {
            if (!fallbackMeshes.TryGetValue(key, out var mesh)) fallbackMeshes[key] = mesh = create();
            return mesh;
        }

        Material[] FallbackEnemyMaterials()
        {
            if (fallbackEnemyMaterials != null) return fallbackEnemyMaterials;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            fallbackEnemyMaterials = new[]
            {
                new Material(shader) { color = new Color(0.2f, 0.22f, 0.25f) },
                new Material(shader) { color = new Color(1f, 0.75f, 0.1f) },
                new Material(shader) { color = new Color(1f, 0.15f, 0.05f) }
            };
            fallbackEnemyMaterials[2].EnableKeyword("_EMISSION");
            return fallbackEnemyMaterials;
        }

        /// <summary>Zbiór przeszkód jednego typu z oknem streamingu po z (indeksy posortowane, wyszukiwanie binarne).</summary>
        sealed class Streamed<T>
        {
            readonly IReadOnlyList<T> items;
            readonly Func<int, T, GameObject> acquire;
            readonly Action<int, GameObject> release;
            readonly int[] byZ;
            readonly float[] sortedZ;
            readonly Dictionary<int, GameObject> active = new Dictionary<int, GameObject>();
            readonly HashSet<int> wanted = new HashSet<int>();
            readonly List<int> toRelease = new List<int>();

            public int ActiveCount => active.Count;
            public IEnumerable<(int, GameObject)> Active
            {
                get { foreach (var pair in active) yield return (pair.Key, pair.Value); }
            }

            public Streamed(ObstacleSpawner owner, IReadOnlyList<T> items, Func<T, float> z,
                Func<int, T, GameObject> acquire, Action<int, GameObject> release)
            {
                this.items = items;
                this.acquire = acquire;
                this.release = release;
                byZ = new int[items.Count];
                for (int i = 0; i < byZ.Length; i++) byZ[i] = i;
                Array.Sort(byZ, (a, b) => z(items[a]).CompareTo(z(items[b])));
                sortedZ = new float[byZ.Length];
                for (int i = 0; i < byZ.Length; i++) sortedZ[i] = z(items[byZ[i]]);
            }

            public void Update(bool all, float zMin, float zMax)
            {
                wanted.Clear();
                if (all) for (int i = 0; i < items.Count; i++) wanted.Add(i);
                else
                    for (int k = LowerBound(zMin); k < sortedZ.Length && sortedZ[k] <= zMax; k++) wanted.Add(byZ[k]);

                toRelease.Clear();
                foreach (var index in active.Keys) if (!wanted.Contains(index)) toRelease.Add(index);
                foreach (var index in toRelease)
                {
                    release(index, active[index]);
                    active.Remove(index);
                }
                foreach (int index in wanted)
                    if (!active.ContainsKey(index)) active[index] = acquire(index, items[index]);
            }

            public void ReleaseAll()
            {
                foreach (var pair in active) release(pair.Key, pair.Value);
                active.Clear();
            }

            int LowerBound(float z)
            {
                int lo = 0, hi = sortedZ.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi) >> 1;
                    if (sortedZ[mid] < z) lo = mid + 1; else hi = mid;
                }
                return lo;
            }
        }
    }
}
