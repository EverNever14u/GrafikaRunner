using System;
using System.Collections.Generic;
using ToTheStars.Core.Game;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;
using ToTheStars.Runtime.Config;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ToTheStars.Runtime.Terrain
{
    /// <summary>
    /// Cienka warstwa Unity nad <see cref="DuneField"/> / <see cref="BankedSurface"/> / <see cref="TerrainMeshBuilder"/>.
    /// Teren dzielony na chunki w siatce 2D (x × z) o stałym rozmiarze — koszt chunka nie zależy od szerokości toru.
    /// Z celem streamingu (gracz) trzyma tylko chunki wokół niego (w obu osiach); bez celu buduje całą trasę.
    /// Parametry toru (wydmy, skarpy) pochodzą z aktywnego <see cref="GameTuning"/>; zmiana presetu lub wartości
    /// w trakcie gry regeneruje tor z tym samym seedem.
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [Header("Seed")]
        [Tooltip("Losowa trasa przy każdym uruchomieniu. Wyłącz, aby użyć stałego seeda (debug).")]
        [SerializeField] bool useRandomSeed = true;
        [SerializeField] int fixedSeed = 12345;

        [Header("Siatka")]
        [SerializeField] float chunkLength = 50f;
        [SerializeField] float chunkWidth = 50f;
        [SerializeField] float segmentSize = 2f;
        [Tooltip("Dodatkowy teren za skarpami, żeby nie było widać krawędzi świata.")]
        [SerializeField] float extraSideWidth = 20f;
        [SerializeField] float lengthBeforeStart = 40f;
        [Tooltip("Minimalna długość terenu za szczytem góry [m]; i tak sięga co najmniej do zasięgu widoczności (wydmy za rampą).")]
        [SerializeField] float lengthAfterPeak = 60f;
        [SerializeField] Material material;

        [Header("Streaming")]
        [Tooltip("Gracz. Puste = cała trasa budowana od razu.")]
        [SerializeField] Transform streamTarget;
        [Tooltip("Ile metrów dalej niż koniec mgły budować teren przed graczem. 0 = dokładnie tak daleko, jak widać we mgle " +
                 "(dalej i tak wszystko ma kolor nieba). Zasięg mgły ustawia DayCycleDirector z presetu.")]
        [SerializeField, Min(0f)] float extraDistanceBeyondFog = 0f;
        [SerializeField] float keepBehind = 60f;
        [SerializeField] float viewDistanceSide = 250f;
        [SerializeField] int maxChunksPerFrame = 4;

        [Header("Dalekie wydmy po bokach (tylko przy streamingu)")]
        [Tooltip("Rozmiar dalekiego chunka [m].")]
        [SerializeField] float farChunkSize = 100f;
        [Tooltip("Oczko siatki dalekich wydm [m] — dużo rzadsze niż przy torze (tam i tak się nie dojeżdża).")]
        [SerializeField] float farSegmentSize = 10f;
        [SerializeField] int maxFarChunksPerFrame = 2;
        const float FarOverlap = 4f;

        readonly Dictionary<Vector2Int, GameObject> chunks = new Dictionary<Vector2Int, GameObject>();
        // daleki chunk: x = indeks kolumny w farSpans, y = wiersz (z)
        readonly Dictionary<Vector2Int, GameObject> farChunks = new Dictionary<Vector2Int, GameObject>();
        readonly List<Vector2Int> farWanted = new List<Vector2Int>();
        List<FarTerrainLayout.Span> farSpans = new List<FarTerrainLayout.Span>();
        float farSpansOuter = -1f;
        Transform farRoot;
        readonly List<Vector2Int> toRemove = new List<Vector2Int>();
        readonly List<Vector2Int> wanted = new List<Vector2Int>();
        Transform chunkRoot;
        float zStart, xStart;
        int columns, rows, segmentsPerChunkX, segmentsPerChunkZ;

        // wartości domyślne, gdy w scenie nie ma GameConfig (np. w testach)
        [NonSerialized] readonly DuneFieldSettings fallbackTerrain = new DuneFieldSettings();
        [NonSerialized] readonly BankSettings fallbackBanks = new BankSettings();
        [NonSerialized] readonly ProgressionSettings fallbackProgression = new ProgressionSettings();
        TuningBinding tuning;

        public DuneField Field { get; private set; }
        public BankedSurface Surface { get; private set; }

        /// <summary>Ustawienia toru z aktywnego presetu — można je zmienić przed <see cref="Generate"/>.</summary>
        public DuneFieldSettings FieldSettings => tuning?.Current != null ? tuning.Current.Terrain : fallbackTerrain;
        public BankSettings BankSettings => tuning?.Current != null ? tuning.Current.Banks : fallbackBanks;
        /// <summary>Krzywa prędkości — wyznacza tempo trasy (odstępy wydm i przeszkód w czasie reakcji).</summary>
        public ProgressionSettings Progression => tuning?.Current != null ? tuning.Current.Progression : fallbackProgression;

        public int TotalChunkCount => columns * rows;
        public int ActiveChunkCount => chunks.Count;
        public float ChunkLength => chunkLength;
        public float ChunkWidth => chunkWidth;
        /// <summary>Wynikowy zasięg streamingu przed graczem: zasięg mgły + <see cref="ExtraDistanceBeyondFog"/>.</summary>
        public float ViewDistanceAhead => Mathf.Max(chunkLength, FogModel.StreamingDistance(fogDistance, extraDistanceBeyondFog));
        public float ExtraDistanceBeyondFog
        {
            get => extraDistanceBeyondFog;
            set => extraDistanceBeyondFog = Mathf.Max(0f, value);
        }
        public float ViewDistanceSide => viewDistanceSide;
        public float KeepBehind => keepBehind;

        public event Action<TerrainGenerator> Generated;

        void Awake()
        {
            tuning = new TuningBinding(OnTuningChanged);
            Generate(useRandomSeed ? Random.Range(1, int.MaxValue) : fixedSeed);
        }

        void OnTuningChanged()
        {
            // regenerujemy tylko, gdy zmieniły się ustawienia terenu (zmiana np. prędkości nie restartuje toru)
            if (Field == null || TerrainSnapshot() == generatedSnapshot) return;
            try
            {
                Generate(Field.Seed);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"{nameof(TerrainGenerator)}: tuning not applied — {e.Message}", this);
            }
        }

        string generatedSnapshot;

        string TerrainSnapshot() => JsonUtility.ToJson(FieldSettings) + JsonUtility.ToJson(BankSettings) + JsonUtility.ToJson(Progression);

        public void SetStreamTarget(Transform target) => streamTarget = target;

        /// <summary>Zasięg mgły (jak daleko cokolwiek widać) — ustawia DayCycleDirector; bez niego (np. w testach) 450 m.</summary>
        public void SetFogDistance(float distance) => fogDistance = Mathf.Max(0f, distance);

        [NonSerialized] float fogDistance = 450f;

        public void Generate(int seed)
        {
            var banks = BankSettings;
            Field = new DuneField(FieldSettings, seed, TrackPace.From(Progression, FieldSettings.trackLength));
            // za rampą (gdy góra opadnie) dalekie wydmy na całej szerokości — tło dla startu w gwiazdy
            Surface = new BankedSurface(Field, banks, seed, Field.TrackEnd + FieldSettings.mountainBackLength);
            generatedSnapshot = TerrainSnapshot();

            DestroyChunks();
            chunkRoot = new GameObject("Chunks").transform;
            chunkRoot.SetParent(transform, false);

            float halfExtent = Field.TrackHalfWidth + banks.bankWidth + extraSideWidth;
            columns = Mathf.Max(1, Mathf.CeilToInt(2f * halfExtent / chunkWidth));
            xStart = -0.5f * columns * chunkWidth;
            zStart = -lengthBeforeStart;
            rows = Mathf.Max(1, Mathf.CeilToInt((WorldEndZ - zStart) / chunkLength));
            segmentsPerChunkX = Mathf.Max(1, Mathf.CeilToInt(chunkWidth / segmentSize));
            segmentsPerChunkZ = Mathf.Max(1, Mathf.CeilToInt(chunkLength / segmentSize));

            // pierwszy zestaw chunków budujemy od razu (bez limitu na klatkę), żeby nie było „dziur” na starcie
            UpdateChunks(int.MaxValue);
            Generated?.Invoke(this);
        }

        void Update()
        {
            if (Field == null || streamTarget == null) return;
            UpdateChunks(maxChunksPerFrame);
            UpdateFarChunks(maxFarChunksPerFrame);
        }

        /// <summary>Koniec budowanego świata: za szczytem co najmniej do zasięgu widoczności (z rampy widać wydmy w tle).</summary>
        float WorldEndZ => Field.TrackEnd + Mathf.Max(lengthAfterPeak, ViewDistanceAhead);

        public int ActiveFarChunkCount => farChunks.Count;
        /// <summary>Rodzic dalekich chunków (wydmy po bokach świata).</summary>
        public Transform FarChunksRoot => farRoot;

        /// <summary>
        /// Dalekie wydmy po bokach: kolumny od krawędzi szczegółowych chunków do zasięgu widoczności (mgła + dodatek),
        /// wiersze jak przy torze (przed graczem do zasięgu, za nim <see cref="keepBehind"/>). Tylko przy streamingu.
        /// </summary>
        void UpdateFarChunks(int budget)
        {
            if (farRoot == null)
            {
                farRoot = new GameObject("FarDunes").transform;
                farRoot.SetParent(transform, false);
            }
            float outer = ViewDistanceAhead;
            if (!Mathf.Approximately(outer, farSpansOuter))
            {
                DestroyFarChunks();
                farSpans = FarTerrainLayout.Columns(-xStart, outer, farChunkSize, FarOverlap);
                farSpansOuter = outer;
            }

            Vector3 p = streamTarget.position;
            int farRows = Mathf.Max(1, Mathf.CeilToInt((WorldEndZ - zStart) / farChunkSize));
            int first = Mathf.Clamp(Mathf.FloorToInt((p.z - keepBehind - zStart) / farChunkSize), 0, farRows - 1);
            int last = Mathf.Clamp(Mathf.FloorToInt((p.z + outer - zStart) / farChunkSize), 0, farRows - 1);

            toRemove.Clear();
            foreach (var key in farChunks.Keys)
                if (key.y < first || key.y > last) toRemove.Add(key);
            foreach (var key in toRemove) DestroyFarChunk(key);

            farWanted.Clear();
            for (int r = first; r <= last; r++)
            for (int c = 0; c < farSpans.Count; c++)
                farWanted.Add(new Vector2Int(c, r));
            farWanted.Sort((a, b) => FarDistanceSq(a, p).CompareTo(FarDistanceSq(b, p)));

            foreach (var key in farWanted)
            {
                if (budget <= 0) break;
                if (farChunks.ContainsKey(key)) continue;
                farChunks[key] = CreateFarChunk(key);
                budget--;
            }
        }

        float FarDistanceSq(Vector2Int key, Vector3 p)
        {
            var span = farSpans[key.x];
            float cx = 0.5f * (span.Min + span.Max) - p.x;
            float cz = zStart + (key.y + 0.5f) * farChunkSize - p.z;
            return cx * cx + cz * cz;
        }

        GameObject CreateFarChunk(Vector2Int key)
        {
            var span = farSpans[key.x];
            float inner = -xStart - FarOverlap; // wewnętrzna krawędź dalekich chunków (pod szczegółowymi)
            float z0 = zStart + key.y * farChunkSize;
            int segX = Mathf.Max(1, Mathf.CeilToInt((span.Max - span.Min) / farSegmentSize));
            int segZ = Mathf.Max(1, Mathf.CeilToInt(farChunkSize / farSegmentSize));
            var data = TerrainMeshBuilder.Build(
                (x, z) => Surface.Height(x, z) + FarTerrainLayout.SkirtOffset(Mathf.Abs(x) - inner),
                span.Min, span.Max, z0, z0 + farChunkSize, segX, segZ);
            return CreateMeshObject($"FarDunes_{key.x}_{key.y}", data, farRoot);
        }

        void DestroyFarChunk(Vector2Int key)
        {
            var go = farChunks[key];
            farChunks.Remove(key);
            if (go == null) return;
            Destroy(go.GetComponent<MeshFilter>().sharedMesh);
            Destroy(go);
        }

        void DestroyFarChunks()
        {
            toRemove.Clear();
            toRemove.AddRange(farChunks.Keys);
            foreach (var key in toRemove) DestroyFarChunk(key);
        }

        void UpdateChunks(int budget)
        {
            CollectWanted();

            toRemove.Clear();
            foreach (var key in chunks.Keys)
                if (!IsWanted(key)) toRemove.Add(key);
            foreach (var key in toRemove) DestroyChunk(key);

            // wanted jest posortowane od najbliższych — najpierw budujemy to, co gracz zobaczy najszybciej
            foreach (var key in wanted)
            {
                if (budget <= 0) break;
                if (chunks.ContainsKey(key)) continue;
                chunks[key] = CreateChunk(key);
                budget--;
            }
        }

        int firstRow, lastRow, firstColumn, lastColumn;

        void CollectWanted()
        {
            if (streamTarget == null)
            {
                firstRow = 0; lastRow = rows - 1;
                firstColumn = 0; lastColumn = columns - 1;
            }
            else
            {
                Vector3 p = streamTarget.position;
                firstRow = Mathf.Clamp(Mathf.FloorToInt((p.z - keepBehind - zStart) / chunkLength), 0, rows - 1);
                lastRow = Mathf.Clamp(Mathf.FloorToInt((p.z + ViewDistanceAhead - zStart) / chunkLength), 0, rows - 1);
                firstColumn = Mathf.Clamp(Mathf.FloorToInt((p.x - viewDistanceSide - xStart) / chunkWidth), 0, columns - 1);
                lastColumn = Mathf.Clamp(Mathf.FloorToInt((p.x + viewDistanceSide - xStart) / chunkWidth), 0, columns - 1);
            }

            wanted.Clear();
            for (int r = firstRow; r <= lastRow; r++)
            for (int c = firstColumn; c <= lastColumn; c++)
                wanted.Add(new Vector2Int(c, r));

            if (streamTarget != null)
            {
                Vector3 p = streamTarget.position;
                wanted.Sort((a, b) => DistanceSq(a, p).CompareTo(DistanceSq(b, p)));
            }
        }

        bool IsWanted(Vector2Int key) =>
            key.x >= firstColumn && key.x <= lastColumn && key.y >= firstRow && key.y <= lastRow;

        float DistanceSq(Vector2Int key, Vector3 p)
        {
            float cx = xStart + (key.x + 0.5f) * chunkWidth - p.x;
            float cz = zStart + (key.y + 0.5f) * chunkLength - p.z;
            return cx * cx + cz * cz;
        }

        GameObject CreateChunk(Vector2Int key)
        {
            float x0 = xStart + key.x * chunkWidth;
            float z0 = zStart + key.y * chunkLength;
            var data = TerrainMeshBuilder.Build(Surface.Height, x0, x0 + chunkWidth,
                z0, z0 + chunkLength, segmentsPerChunkX, segmentsPerChunkZ);
            return CreateMeshObject($"DuneChunk_{key.x}_{key.y}", data, chunkRoot);
        }

        GameObject CreateMeshObject(string name, MeshData data, Transform parent)
        {
            var mesh = new Mesh { name = name };
            if (data.vertices.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.vertices);
            mesh.SetNormals(data.normals);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            return go;
        }

        void DestroyChunk(Vector2Int key)
        {
            var go = chunks[key];
            chunks.Remove(key);
            if (go == null) return;
            // siatki tworzone w runtime nie są sprzątane razem z GameObjectem
            Destroy(go.GetComponent<MeshFilter>().sharedMesh);
            Destroy(go);
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            DestroyChunks();
        }

        void DestroyChunks()
        {
            toRemove.Clear();
            toRemove.AddRange(chunks.Keys);
            foreach (var key in toRemove) DestroyChunk(key);
            if (chunkRoot != null) Destroy(chunkRoot.gameObject);
            chunkRoot = null;

            DestroyFarChunks();
            if (farRoot != null) Destroy(farRoot.gameObject);
            farRoot = null;
            farSpansOuter = -1f;
        }
    }
}
