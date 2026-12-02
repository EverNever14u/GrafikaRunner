using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class StarFieldBuilderTests
    {
        [Test]
        public void Builds_OneTrianglePerStar_OnTheSphere()
        {
            var m = StarFieldBuilder.Build(count: 300, radius: 800f, starSize: 2f, seed: 3);

            Assert.AreEqual(300 * 3, m.vertices.Length);
            Assert.AreEqual(m.vertices.Length, m.triangles.Length);
            foreach (var v in m.vertices) Assert.AreEqual(800f, v.magnitude, 4f);
        }

        [Test]
        public void Stars_FaceTheCenter()
        {
            var m = StarFieldBuilder.Build(50, 800f, 2f, 1);
            for (int i = 0; i < m.vertices.Length; i++)
                Assert.Less(Vector3.Dot(m.normals[i], m.vertices[i].normalized), -0.9f);
        }

        [Test]
        public void Stars_AreAllAboveTheHorizon()
        {
            // pod horyzontem jest mgła w kolorze nieba (nie ziemia) — gwiazdy nie mogą tam świecić
            var m = StarFieldBuilder.Build(500, 800f, 2f, 7);
            Assert.GreaterOrEqual(m.vertices.Min(v => v.y), 0f);
        }

        [Test]
        public void IsDeterministic()
        {
            var a = StarFieldBuilder.Build(20, 800f, 2f, 9).vertices;
            var b = StarFieldBuilder.Build(20, 800f, 2f, 9).vertices;
            CollectionAssert.AreEqual(a, b);
        }
    }
}
