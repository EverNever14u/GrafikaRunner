using System.Collections;
using NUnit.Framework;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class TerrainGeneratorTests
    {
        GameObject root;
        TerrainGenerator generator;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("TerrainUnderTest");
            generator = root.AddComponent<TerrainGenerator>();
        }

        [TearDown]
        public void TearDown() => Object.Destroy(root);

        [UnityTest]
        public IEnumerator Generate_CreatesChunksCoveringWholeTrack()
        {
            generator.Generate(42);
            yield return null;

            var filters = root.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(generator.ChunkCount, filters.Length);
            Assert.Greater(filters.Length, 1);

            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var f in filters)
            {
                var b = f.GetComponent<MeshRenderer>().bounds;
                minZ = Mathf.Min(minZ, b.min.z);
                maxZ = Mathf.Max(maxZ, b.max.z);
            }

            Assert.LessOrEqual(minZ, 0f);
            Assert.GreaterOrEqual(maxZ, generator.Profile.TrackEnd);
        }

        [UnityTest]
        public IEnumerator Generate_MeshVerticesMatchSurfaceHeight()
        {
            generator.Generate(7);
            yield return null;

            var filter = root.GetComponentsInChildren<MeshFilter>()[3];
            var vertices = filter.sharedMesh.vertices;
            for (int i = 0; i < vertices.Length; i += 37)
            {
                Vector3 w = filter.transform.TransformPoint(vertices[i]);
                Assert.AreEqual(generator.Surface.Height(w.x, w.z), w.y, 1e-3f, $"vertex {w}");
            }
        }

        [UnityTest]
        public IEnumerator Generate_Twice_ReplacesPreviousChunks()
        {
            generator.Generate(1);
            yield return null;
            generator.Generate(2);
            yield return null;

            Assert.AreEqual(generator.ChunkCount, root.GetComponentsInChildren<MeshFilter>().Length);
            Assert.AreEqual(2, generator.Profile.Seed);
        }
    }
}
