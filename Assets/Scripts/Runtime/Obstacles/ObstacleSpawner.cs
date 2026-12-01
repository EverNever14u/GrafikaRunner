using System;
using System.Collections.Generic;
using ToTheStars.Core.Obstacles;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.Obstacles
{
    /// <summary>
    /// Cienka warstwa Unity nad <see cref="RockPlacer"/> / <see cref="ObstacleField"/>: po każdym wygenerowaniu terenu
    /// rozmieszcza skały (dane) i pokazuje ich modele — prefaby wariantów skalowane do promienia i wysokości skały.
    /// Z celem streamingu (gracz) istnieją tylko obiekty skał w oknie wokół niego, a obiekty są ponownie używane (pula).
    /// Zderzenia korzystają z danych (<see cref="Field"/>), nie z obiektów — streaming ich nie zmienia.
    /// </summary>
    public class ObstacleSpawner : MonoBehaviour
    {
        [SerializeField] TerrainGenerator terrain;
        [Tooltip("Prefaby wariantów skał (model o promieniu 1 i wysokości 1, spód na y = 0).")]
        [SerializeField] GameObject[] rockPrefabs = new GameObject[0];
        [SerializeField] Material fallbackMaterial;

        [Header("Streaming")]
        [Tooltip("Gracz. Puste = wszystkie skały jako obiekty.")]
        [SerializeField] Transform streamTarget;
        [SerializeField] float viewDistanceAhead = 450f;
        [SerializeField] float keepBehind = 40f;

        [NonSerialized] readonly ObstacleSettings fallbackSettings = new ObstacleSettings();
        readonly Dictionary<int, GameObject> active = new Dictionary<int, GameObject>();
        readonly Dictionary<int, Stack<GameObject>> pools = new Dictionary<int, Stack<GameObject>>();
        readonly Dictionary<int, Mesh> fallbackMeshes = new Dictionary<int, Mesh>();
        readonly List<int> toRelease = new List<int>();
        readonly HashSet<int> wanted = new HashSet<int>();
        TuningBinding tuning;
        Transform rocksRoot, poolRoot;
        string spawnedSnapshot;
        IReadOnlyList<RockSpec> overrideRocks;
        int[] byZ = new int[0];   // indeksy skał posortowane po z (do szybkiego wyboru okna)
        float[] sortedZ = new float[0];

        public ObstacleField Field { get; private set; }
        public ObstacleSettings Settings => tuning?.Current != null ? tuning.Current.Obstacles : fallbackSettings;

        /// <summary>Rodzic aktywnych (widocznych) obiektów skał.</summary>
        public Transform RocksRoot => rocksRoot;
        public int SpawnedCount => active.Count;
        /// <summary>Ile obiektów skał utworzono łącznie (z pulą rośnie tylko do rozmiaru okna).</summary>
        public int CreatedObjectCount { get; private set; }
        public float ViewDistanceAhead => viewDistanceAhead;
        public float KeepBehind => keepBehind;

        public event Action<ObstacleSpawner> Spawned;

        void Awake()
        {
            tuning = new TuningBinding(OnTuningChanged);
            rocksRoot = new GameObject("Rocks").transform;
            rocksRoot.SetParent(transform, false);
            poolRoot = new GameObject("RockPool").transform;
            poolRoot.SetParent(transform, false);
        }

        void Start()
        {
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

        /// <summary>Podmienia losowe rozmieszczenie na podane skały (testy, scenariusze).</summary>
        public void UseRocks(IReadOnlyList<RockSpec> rocks)
        {
            overrideRocks = rocks;
            Spawn();
        }

        void Update()
        {
            if (Field != null && streamTarget != null) UpdateVisible();
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
            foreach (var m in fallbackMeshes.Values) if (m != null) Destroy(m);
        }

        void OnTerrainGenerated(TerrainGenerator _)
        {
            overrideRocks = null;
            Spawn();
        }

        void OnTuningChanged()
        {
            if (terrain != null && terrain.Field != null && JsonUtility.ToJson(Settings) != spawnedSnapshot) Spawn();
        }

        void Spawn()
        {
            var settings = Settings;
            var field = terrain.Field;
            var rocks = overrideRocks ?? new RockPlacer(settings, field, settings.startClearance,
                terrain.FieldSettings.DuneZoneEnd, field.Seed).Generate();

            Field = new ObstacleField(rocks);
            spawnedSnapshot = JsonUtility.ToJson(settings);
            BuildZIndex();

            ReleaseAll();
            UpdateVisible();
            Spawned?.Invoke(this);
        }

        void BuildZIndex()
        {
            int n = Field.Count;
            byZ = new int[n];
            for (int i = 0; i < n; i++) byZ[i] = i;
            Array.Sort(byZ, (a, b) => Field[a].Z.CompareTo(Field[b].Z));
            sortedZ = new float[n];
            for (int i = 0; i < n; i++) sortedZ[i] = Field[byZ[i]].Z;
        }

        /// <summary>Pokazuje skały w oknie wokół celu (lub wszystkie bez celu), resztę oddaje do puli.</summary>
        void UpdateVisible()
        {
            wanted.Clear();
            if (streamTarget == null)
            {
                for (int i = 0; i < Field.Count; i++) wanted.Add(i);
            }
            else
            {
                float z = streamTarget.position.z;
                int from = LowerBound(z - keepBehind);
                for (int k = from; k < sortedZ.Length && sortedZ[k] <= z + viewDistanceAhead; k++) wanted.Add(byZ[k]);
            }

            toRelease.Clear();
            foreach (var index in active.Keys) if (!wanted.Contains(index)) toRelease.Add(index);
            foreach (var index in toRelease) Release(index);

            foreach (int index in wanted)
                if (!active.ContainsKey(index)) active[index] = Acquire(index, Field[index]);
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

        GameObject Acquire(int index, RockSpec rock)
        {
            int variant = VariantKey(rock.Variant);
            GameObject go = pools.TryGetValue(variant, out var pool) && pool.Count > 0 ? pool.Pop() : CreateObject(variant);

            go.transform.SetParent(rocksRoot, false);
            go.name = $"Rock_{index}";
            go.transform.SetPositionAndRotation(new Vector3(rock.X, rock.BaseY, rock.Z), Quaternion.Euler(0f, rock.Yaw, 0f));
            go.transform.localScale = new Vector3(rock.Radius, rock.Height, rock.Radius);
            go.SetActive(true);
            return go;
        }

        void Release(int index)
        {
            var go = active[index];
            active.Remove(index);
            if (go == null) return;
            go.SetActive(false);
            go.transform.SetParent(poolRoot, false);
            int variant = VariantKey(ParseVariant(go));
            if (!pools.TryGetValue(variant, out var pool)) pools[variant] = pool = new Stack<GameObject>();
            pool.Push(go);
        }

        void ReleaseAll()
        {
            toRelease.Clear();
            toRelease.AddRange(active.Keys);
            foreach (var index in toRelease) Release(index);
        }

        GameObject CreateObject(int variant)
        {
            CreatedObjectCount++;
            var prefab = HasPrefabs ? rockPrefabs[variant] : null;
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, rocksRoot);
            }
            else
            {
                go = new GameObject();
                go.AddComponent<MeshFilter>().sharedMesh = FallbackMesh(variant);
                var renderer = go.AddComponent<MeshRenderer>();
                if (fallbackMaterial != null) renderer.sharedMaterial = fallbackMaterial;
            }
            go.AddComponent<RockVariantTag>().Variant = variant;
            return go;
        }

        Mesh FallbackMesh(int variant)
        {
            if (fallbackMeshes.TryGetValue(variant, out var mesh)) return mesh;
            mesh = MeshDataConverter.ToMesh(RockMeshBuilder.Build(variant), $"Rock_{variant}");
            fallbackMeshes[variant] = mesh;
            return mesh;
        }

        bool HasPrefabs => rockPrefabs != null && rockPrefabs.Length > 0;
        int VariantKey(int variant) => HasPrefabs ? variant % rockPrefabs.Length : variant;
        static int ParseVariant(GameObject go) => go.TryGetComponent(out RockVariantTag tag) ? tag.Variant : 0;
    }
}
