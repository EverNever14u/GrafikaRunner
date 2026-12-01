using System;
using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Ship;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Ship
{
    public class ObjExporterTests
    {
        static MeshData Triangle(float x) => new MeshData
        {
            vertices = new[] { new Vector3(x, 0, 0), new Vector3(x, 0, 1), new Vector3(x + 1, 0, 0) },
            normals = new[] { Vector3.up, Vector3.up, Vector3.up },
            triangles = new[] { 0, 1, 2 }
        };

        static string[] Lines(string obj) => obj.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

        [Test]
        public void Export_WritesVerticesNormalsFacesAndMaterialGroups()
        {
            string obj = ObjExporter.Export("Test", new[] { Triangle(0), Triangle(5) }, new[] { "Hull", "Accent" });
            var lines = Lines(obj);

            Assert.AreEqual(6, lines.Count(l => l.StartsWith("v ")));
            Assert.AreEqual(6, lines.Count(l => l.StartsWith("vn ")));
            Assert.AreEqual(2, lines.Count(l => l.StartsWith("f ")));
            CollectionAssert.AreEqual(new[] { "usemtl Hull", "usemtl Accent" },
                lines.Where(l => l.StartsWith("usemtl")).ToArray());
        }

        [Test]
        public void Export_FlipsHandedness_ForBlender()
        {
            // Unity: lewoskrętny układ; OBJ/Blender: prawoskrętny → x odwrócone, kolejność wierzchołków odwrócona
            var lines = Lines(ObjExporter.Export("Test", new[] { Triangle(2) }, new[] { "Hull" }));

            Assert.AreEqual("v -2 0 0", lines.First(l => l.StartsWith("v ")));
            Assert.AreEqual("f 1//1 3//3 2//2", lines.First(l => l.StartsWith("f ")));
        }

        [Test]
        public void Export_UsesInvariantCulture()
        {
            var part = Triangle(0.5f);
            string obj = ObjExporter.Export("Test", new[] { part }, new[] { "Hull" });

            StringAssert.Contains("v -0.5 0 0", obj);
            StringAssert.DoesNotContain(",5", obj);
        }

        [Test]
        public void Export_MismatchedNames_Throws()
        {
            Assert.Throws<ArgumentException>(() => ObjExporter.Export("Test", new[] { Triangle(0) }, new string[0]));
        }
    }
}
