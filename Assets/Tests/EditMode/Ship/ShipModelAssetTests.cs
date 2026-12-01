using NUnit.Framework;
using ToTheStars.Runtime.Ship;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Ship
{
    /// <summary>Pilnuje, że statek istnieje w projekcie jako zwykły model (siatka + prefab), a nie tylko w kodzie.</summary>
    public class ShipModelAssetTests
    {
        const string PrefabPath = "Assets/Models/Ship/Ship.prefab";
        const string MeshPath = "Assets/Models/Ship/ShipMesh.asset";
        const string ObjPath = "Assets/Models/Ship/Ship.obj";

        [Test]
        public void ShipPrefab_ExistsWithBakedMeshAndMaterials()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);

            var filter = prefab.GetComponent<MeshFilter>();
            var renderer = prefab.GetComponent<MeshRenderer>();
            Assert.IsNotNull(prefab.GetComponent<ShipVisual>());
            Assert.IsNotNull(filter.sharedMesh);
            Assert.AreEqual(MeshPath, AssetDatabase.GetAssetPath(filter.sharedMesh), "mesh must be a project asset");
            Assert.AreEqual(4, filter.sharedMesh.subMeshCount);
            Assert.AreEqual(4, renderer.sharedMaterials.Length);
            foreach (var m in renderer.sharedMaterials) Assert.IsNotNull(m);
        }

        [Test]
        public void ShipObj_ExistsForEditingInBlender()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Object>(ObjPath), ObjPath);
        }
    }
}
