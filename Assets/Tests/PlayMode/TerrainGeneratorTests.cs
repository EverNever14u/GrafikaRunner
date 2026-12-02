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
        GameObject target;
        TerrainGenerator generator;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("TerrainUnderTest");
            generator = root.AddComponent<TerrainGenerator>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(root);
            if (target != null) Object.Destroy(target);
        }

        static void Bounds(GameObject root, out float minZ, out float maxZ)
        {
            minZ = float.MaxValue; maxZ = float.MinValue;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                minZ = Mathf.Min(minZ, r.bounds.min.z);
                maxZ = Mathf.Max(maxZ, r.bounds.max.z);
            }
        }

        [UnityTest]
        public IEnumerator Generate_WithoutStreamTarget_CreatesChunksCoveringWholeTrack()
        {
            generator.Generate(42);
            yield return null;

            Assert.AreEqual(generator.TotalChunkCount, root.GetComponentsInChildren<MeshFilter>().Length);
            Assert.AreEqual(generator.TotalChunkCount, generator.ActiveChunkCount);

            Bounds(root, out float minZ, out float maxZ);
            Assert.LessOrEqual(minZ, 0f);
            Assert.GreaterOrEqual(maxZ, generator.Field.TrackEnd);
        }

        [UnityTest]
        public IEnumerator Generate_MeshVerticesMatchSurfaceHeight()
        {
            generator.Generate(7);
            yield return null;

            var filter = root.GetComponentsInChildren<MeshFilter>()[4];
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

            Assert.AreEqual(generator.TotalChunkCount, root.GetComponentsInChildren<MeshFilter>().Length);
            Assert.AreEqual(2, generator.Field.Seed);
        }

        [UnityTest]
        public IEnumerator Streaming_KeepsOnlyChunksAroundTarget()
        {
            target = new GameObject("StreamTarget");
            target.transform.position = new Vector3(0f, 0f, 0f);
            generator.SetStreamTarget(target.transform);
            generator.Generate(3);
            yield return null;

            Assert.Less(generator.ActiveChunkCount, generator.TotalChunkCount);
            Bounds(root, out _, out float maxNear);
            Assert.GreaterOrEqual(maxNear, generator.ViewDistanceAhead);
            Assert.Less(maxNear, generator.Field.TrackEnd);

            target.transform.position = new Vector3(0f, 0f, generator.Field.TrackEnd - 100f);
            for (int i = 0; i < 60; i++) yield return null;

            Bounds(root, out float minFar, out float maxFar);
            Assert.Greater(minFar, 100f, "chunks far behind the target should be removed");
            Assert.GreaterOrEqual(maxFar, generator.Field.TrackEnd);
        }

        [UnityTest]
        public IEnumerator Streaming_BuildsLowDetailFarDunes_OnBothSides_UpToTheFog()
        {
            target = new GameObject("StreamTarget");
            generator.SetStreamTarget(target.transform);
            generator.SetFogDistance(320f);
            generator.Generate(11);
            for (int i = 0; i < 30; i++) yield return null;

            Assert.Greater(generator.ActiveFarChunkCount, 0, "dunes beside the track");
            float minX = float.MaxValue, maxX = float.MinValue, nearestToTrack = float.MaxValue;
            foreach (var f in generator.FarChunksRoot.GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>();
                minX = Mathf.Min(minX, r.bounds.min.x);
                maxX = Mathf.Max(maxX, r.bounds.max.x);
                foreach (var v in f.sharedMesh.vertices)
                    nearestToTrack = Mathf.Min(nearestToTrack, Mathf.Abs(f.transform.TransformPoint(v).x));
                Assert.Less(f.sharedMesh.vertexCount, 4000, "low detail far away");
                Assert.IsNull(f.GetComponent<Collider>(), "decoration only");
            }
            Assert.LessOrEqual(minX, -320f, "left side reaches the fog");
            Assert.GreaterOrEqual(maxX, 320f, "right side reaches the fog");
            float trackAndBank = generator.Field.TrackHalfWidth + generator.BankSettings.bankWidth;
            Assert.Greater(nearestToTrack, trackAndBank, "far dunes never cover the track or the bank");
        }

        [UnityTest]
        public IEnumerator Terrain_ContinuesBeyondThePeak_AsFarAsTheFog()
        {
            generator.SetFogDistance(320f);
            generator.Generate(13);
            yield return null;
            Bounds(root, out _, out float maxZ);
            Assert.GreaterOrEqual(maxZ, generator.Field.TrackEnd + 320f, "dunes behind the ramp, not the edge of the world");
        }

        [UnityTest]
        public IEnumerator WithoutStreamTarget_NoFarDunes()
        {
            generator.Generate(12);
            yield return null;
            Assert.AreEqual(0, generator.ActiveFarChunkCount, "whole-track mode (tests, editor) stays as it was");
        }

        [UnityTest]
        public IEnumerator Streaming_WideTrack_KeepsChunkCountBounded()
        {
            target = new GameObject("StreamTarget");
            generator.FieldSettings.trackHalfWidth = 360f; // tor 10× szerszy — zmiana jednej liczby
            generator.SetStreamTarget(target.transform);
            generator.Generate(5);
            yield return null;

            int columnsInView = Mathf.CeilToInt(2f * generator.ViewDistanceSide / generator.ChunkWidth) + 1;
            int rowsInView = Mathf.CeilToInt((generator.ViewDistanceAhead + generator.KeepBehind) / generator.ChunkLength) + 1;

            Assert.AreEqual(360f, generator.Field.TrackHalfWidth, 1e-4f);
            Assert.Less(generator.ActiveChunkCount, generator.TotalChunkCount);
            Assert.LessOrEqual(generator.ActiveChunkCount, columnsInView * rowsInView);

            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
                Assert.LessOrEqual(f.sharedMesh.vertexCount, 65535, "chunk mesh size must not depend on track width");
        }
    }
}
