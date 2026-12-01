using System;
using ToTheStars.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ToTheStars.Runtime.Terrain
{
    /// <summary>
    /// Cienka warstwa Unity nad <see cref="DuneProfile"/> / <see cref="TerrainSurface"/> /
    /// <see cref="TerrainMeshBuilder"/>: tworzy chunki siatki dla całej trasy.
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [Header("Profil trasy")]
        [SerializeField] DuneSettings dunes = new DuneSettings();
        [SerializeField] BankSettings banks = new BankSettings();

        [Header("Seed")]
        [Tooltip("Losowa trasa przy każdym uruchomieniu. Wyłącz, aby użyć stałego seeda (debug).")]
        [SerializeField] bool useRandomSeed = true;
        [SerializeField] int fixedSeed = 12345;

        [Header("Siatka")]
        [SerializeField] float chunkLength = 50f;
        [SerializeField] float segmentLength = 2.5f;
        [SerializeField] float segmentWidth = 3f;
        [Tooltip("Dodatkowy teren za skarpami, żeby nie było widać krawędzi świata.")]
        [SerializeField] float extraSideWidth = 20f;
        [SerializeField] float lengthBeforeStart = 40f;
        [SerializeField] float lengthAfterPeak = 60f;
        [SerializeField] Material material;

        Transform chunkRoot;

        public DuneProfile Profile { get; private set; }
        public TerrainSurface Surface { get; private set; }
        public int ChunkCount { get; private set; }

        public event Action<TerrainGenerator> Generated;

        void Awake()
        {
            Generate(useRandomSeed ? Random.Range(1, int.MaxValue) : fixedSeed);
        }

        public void Generate(int seed)
        {
            Profile = new DuneProfile(dunes, seed);
            Surface = new TerrainSurface(Profile, banks, seed);

            DestroyChunks();
            chunkRoot = new GameObject("Chunks").transform;
            chunkRoot.SetParent(transform, false);

            float halfExtent = banks.trackHalfWidth + banks.bankWidth + extraSideWidth;
            int segmentsX = Mathf.Max(1, Mathf.CeilToInt(2f * halfExtent / segmentWidth));
            int segmentsZ = Mathf.Max(1, Mathf.CeilToInt(chunkLength / segmentLength));

            float zStart = -lengthBeforeStart;
            float zEnd = Profile.TrackEnd + lengthAfterPeak;
            ChunkCount = Mathf.CeilToInt((zEnd - zStart) / chunkLength);

            for (int i = 0; i < ChunkCount; i++)
            {
                float z0 = zStart + i * chunkLength;
                var data = TerrainMeshBuilder.Build(Surface.Height, -halfExtent, halfExtent,
                    z0, z0 + chunkLength, segmentsX, segmentsZ);
                CreateChunk(i, data);
            }

            Generated?.Invoke(this);
        }

        void OnDestroy() => DestroyChunks();

        void DestroyChunks()
        {
            if (chunkRoot == null) return;
            // siatki tworzone w runtime nie są sprzątane razem z GameObjectem — usuwamy je ręcznie
            foreach (var filter in chunkRoot.GetComponentsInChildren<MeshFilter>())
                Destroy(filter.sharedMesh);
            Destroy(chunkRoot.gameObject);
            chunkRoot = null;
        }

        void CreateChunk(int index, MeshData data)
        {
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
        }
    }
}
