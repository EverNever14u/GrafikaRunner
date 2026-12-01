using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    /// <summary>Skały istnieją w projekcie jako zwykłe modele (siatka + prefab) dla każdego wariantu.</summary>
    public class RockModelAssetTests
    {
        [Test]
        public void EveryRockVariant_HasPrefabWithBakedMeshAndMaterial()
        {
            int variants = new ObstacleSettings().variantCount;
            for (int i = 0; i < variants; i++)
            {
                string prefabPath = $"Assets/Models/Rocks/Rock_{i}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.IsNotNull(prefab, prefabPath);

                var mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(mesh, prefabPath);
                Assert.AreEqual($"Assets/Models/Rocks/RockMesh_{i}.asset", AssetDatabase.GetAssetPath(mesh));
                Assert.IsNotNull(prefab.GetComponent<MeshRenderer>().sharedMaterial, prefabPath);
                Assert.AreEqual(1f, mesh.bounds.max.y, 1e-3f, "unit height");
            }
        }
    }
}
