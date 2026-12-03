using System.IO;
using ToTheStars.Core.Obstacles;
using ToTheStars.Runtime;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Wypieka warianty skał (<see cref="RockMeshBuilder"/>) do zwykłych modeli w projekcie:
    /// <c>Assets/Models/Rocks/RockMesh_N.asset</c> + <c>Rock_N.prefab</c> (+ <c>Rock_N.obj</c> do Blendera).
    /// Model ma promień 1 i wysokość 1 — <c>ObstacleSpawner</c> skaluje go do rozmiaru skały.
    /// </summary>
    public static class RockModelBaker
    {
        public const string Folder = "Assets/Models/Rocks";
        const string MaterialPath = "Assets/Materials/Rock.mat";

        [MenuItem("Tools/To The Stars/Bake Rock Models")]
        public static void Bake()
        {
            EnsureFolder();
            var material = EnsureMaterial();
            int variants = new ObstacleSettings().variantCount;

            for (int i = 0; i < variants; i++)
            {
                var data = RockMeshBuilder.Build(seed: 1000 + i * 17);
                var mesh = SaveMesh(MeshDataConverter.ToMesh(data, $"RockMesh_{i}"), $"{Folder}/RockMesh_{i}.asset");
                File.WriteAllText($"{Folder}/Rock_{i}.obj",
                    Core.Ship.ObjExporter.Export($"Rock_{i}", new[] { data }, new[] { "Rock" }));
                SavePrefab(mesh, material, $"{Folder}/Rock_{i}.prefab");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Rock models baked: {variants} variants in {Folder}");
        }

        static Mesh SaveMesh(Mesh fresh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }
            string name = fresh.name;
            existing.Clear();
            EditorUtility.CopySerialized(fresh, existing);
            existing.name = name;
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static void SavePrefab(Mesh mesh, Material material, string path)
        {
            bool isNew = !File.Exists(path);
            var root = isNew ? new GameObject(Path.GetFileNameWithoutExtension(path)) : PrefabUtility.LoadPrefabContents(path);
            try
            {
                var filter = root.TryGetComponent(out MeshFilter f) ? f : root.AddComponent<MeshFilter>();
                var renderer = root.TryGetComponent(out MeshRenderer r) ? r : root.AddComponent<MeshRenderer>();
                filter.sharedMesh = mesh;
                renderer.sharedMaterial = material;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (isNew) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Material EnsureMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            // piaskowiec z koloru piasku (ModelPalette) — skały należą do pustyni
            var sand = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sand.mat");
            Color sandColor = sand != null ? sand.GetColor("_BaseColor") : new Color(0.81f, 0.55f, 0.26f);
            ModelPaletteApplier.Apply(material,
                new Core.Game.ModelMaterial(Core.Game.ModelPalette.Sandstone(sandColor), Core.Game.ModelPalette.SandstoneSmoothness));
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Models", "Rocks");
        }
    }
}
