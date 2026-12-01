using System;
using System.Collections.Generic;
using ToTheStars.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ToTheStars.Runtime.Terrain
{
    /// <summary>
    /// Cienka warstwa Unity nad <see cref="DuneField"/> / <see cref="BankedSurface"/> / <see cref="TerrainMeshBuilder"/>.
    /// Z celem streamingu (gracz) trzyma tylko chunki wokół niego; bez celu buduje całą trasę.
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [Header("Tor")]
        [SerializeField] DuneFieldSettings field = new DuneFieldSettings();
        [SerializeField] BankSettings banks = new BankSettings();

        [Header("Seed")]
        [Tooltip("Losowa trasa przy każdym uruchomieniu. Wyłącz, aby użyć stałego seeda (debug).")]
        [SerializeField] bool useRandomSeed = true;
        [SerializeField] int fixedSeed = 12345;

        [Header("Siatka")]
        [SerializeField] float chunkLength = 50f;
        [SerializeField] float segmentLength = 2f;
        [SerializeField] float segmentWidth = 2f;
        [Tooltip("Dodatkowy teren za skarpami, żeby nie było widać krawędzi świata.")]
        [SerializeField] float extraSideWidth = 20f;
        [SerializeField] float lengthBeforeStart = 40f;
        [SerializeField] float lengthAfterPeak = 60f;
        [SerializeField] Material material;

        [Header("Streaming")]
        [Tooltip("Gracz. Puste = cała trasa budowana od razu.")]
        [SerializeField] Transform streamTarget;
        [SerializeField] float viewDistanceAhead = 450f;
        [SerializeField] float keepBehind = 60f;
        [SerializeField] int maxChunksPerFrame = 2;

        readonly Dictionary<int, GameObject> chunks = new Dictionary<int, GameObject>();
        readonly List<int> toRemove = new List<int>();
        Transform chunkRoot;
        float zStart;
        int segmentsX, segmentsZ;
        float halfExtent;

        public DuneField Field { get; private set; }
        public BankedSurface Surface { get; private set; }
        public int TotalChunkCount { get; private set; }
        public int ActiveChunkCount => chunks.Count;
        public float ViewDistanceAhead => viewDistanceAhead;

        public event Action<TerrainGenerator> Generated;

        void Awake()
        {
            Generate(useRandomSeed ? Random.Range(1, int.MaxValue) : fixedSeed);
        }

        public void SetStreamTarget(Transform target) => streamTarget = target;

        public void Generate(int seed)
        {
            Field = new DuneField(field, seed);
            Surface = new BankedSurface(Field, banks, seed);

            DestroyChunks();
            chunkRoot = new GameObject("Chunks").transform;
            chunkRoot.SetParent(transform, false);

            halfExtent = Field.TrackHalfWidth + banks.bankWidth + extraSideWidth;
            segmentsX = Mathf.Max(1, Mathf.CeilToInt(2f * halfExtent / segmentWidth));
            segmentsZ = Mathf.Max(1, Mathf.CeilToInt(chunkLength / segmentLength));
            zStart = -lengthBeforeStart;
            TotalChunkCount = Mathf.CeilToInt((Field.TrackEnd + lengthAfterPeak - zStart) / chunkLength);

            // pierwszy zestaw chunków budujemy od razu (bez limitu na klatkę), żeby nie było „dziur” na starcie
            UpdateChunks(int.MaxValue);
            Generated?.Invoke(this);
        }

        void Update()
        {
            if (Field != null && streamTarget != null) UpdateChunks(maxChunksPerFrame);
        }

        void UpdateChunks(int budget)
        {
            GetWantedRange(out int first, out int last);

            toRemove.Clear();
            foreach (var index in chunks.Keys)
                if (index < first || index > last) toRemove.Add(index);
            foreach (var index in toRemove) DestroyChunk(index);

            for (int i = first; i <= last && budget > 0; i++)
            {
                if (chunks.ContainsKey(i)) continue;
                chunks[i] = CreateChunk(i);
                budget--;
            }
        }

        void GetWantedRange(out int first, out int last)
        {
            if (streamTarget == null)
            {
                first = 0;
                last = TotalChunkCount - 1;
                return;
            }

            float z = streamTarget.position.z;
            first = Mathf.Clamp(Mathf.FloorToInt((z - keepBehind - zStart) / chunkLength), 0, TotalChunkCount - 1);
            last = Mathf.Clamp(Mathf.FloorToInt((z + viewDistanceAhead - zStart) / chunkLength), 0, TotalChunkCount - 1);
        }

        GameObject CreateChunk(int index)
        {
            float z0 = zStart + index * chunkLength;
            var data = TerrainMeshBuilder.Build(Surface.Height, -halfExtent, halfExtent,
                z0, z0 + chunkLength, segmentsX, segmentsZ);

            var mesh = new Mesh { name = $"DuneChunk_{index}" };
            if (data.vertices.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.vertices);
            mesh.SetNormals(data.normals);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(mesh.name);
            go.transform.SetParent(chunkRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            return go;
        }

        void DestroyChunk(int index)
        {
            var go = chunks[index];
            chunks.Remove(index);
            if (go == null) return;
            // siatki tworzone w runtime nie są sprzątane razem z GameObjectem
            Destroy(go.GetComponent<MeshFilter>().sharedMesh);
            Destroy(go);
        }

        void OnDestroy() => DestroyChunks();

        void DestroyChunks()
        {
            toRemove.Clear();
            toRemove.AddRange(chunks.Keys);
            foreach (var index in toRemove) DestroyChunk(index);
            if (chunkRoot != null) Destroy(chunkRoot.gameObject);
            chunkRoot = null;
        }
    }
}
