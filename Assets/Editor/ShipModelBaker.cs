using System.IO;
using ToTheStars.Core.Ship;
using ToTheStars.Runtime.Ship;
using UnityEditor;
using UnityEngine;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Zamienia proceduralny statek w zwykły model w projekcie:
    /// <list type="bullet">
    /// <item><c>ShipMesh.asset</c> — siatka (4 submeshe) używana przez prefab,</item>
    /// <item><c>Ship.obj</c> — ten sam model do edycji w Blenderze,</item>
    /// <item><c>Ship.prefab</c> — model z materiałami i komponentem <see cref="ShipVisual"/>.</item>
    /// </list>
    /// Ponowne wypiekanie aktualizuje istniejące pliki (zachowuje GUID-y, więc odwołania w scenach zostają).
    /// Edycja w Blenderze: zaimportuj Ship.obj, zmień, wyeksportuj (np. FBX) i podmień siatkę w MeshFilter prefabu.
    /// </summary>
    public static class ShipModelBaker
    {
        public const string Folder = "Assets/Models/Ship";
        public const string MeshPath = Folder + "/ShipMesh.asset";
        public const string ObjPath = Folder + "/Ship.obj";
        public const string PrefabPath = Folder + "/Ship.prefab";

        static readonly string[] MaterialPaths =
        {
            "Assets/Materials/ShipHull.mat",
            "Assets/Materials/ShipAccent.mat",
            "Assets/Materials/ShipCanopy.mat",
            "Assets/Materials/ShipEngine.mat"
        };

        [MenuItem("Tools/To The Stars/Bake Ship Model")]
        public static void Bake()
        {
            EnsureFolder(Folder);
            var parts = ShipMeshBuilder.Build();

            var mesh = SaveMesh(ShipMeshFactory.CreateMesh(parts, "ShipMesh"));
            File.WriteAllText(ObjPath, ObjExporter.Export("Ship", parts.All, ShipMeshParts.PartNames));
            AssetDatabase.ImportAsset(ObjPath);
            SavePrefab(mesh);

            AssetDatabase.SaveAssets();
            Debug.Log($"Ship model baked: {PrefabPath}, {MeshPath}, {ObjPath}");
        }

        static Mesh SaveMesh(Mesh fresh)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, MeshPath);
                return fresh;
            }

            existing.Clear();
            EditorUtility.CopySerialized(fresh, existing);
            existing.name = "ShipMesh";
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static void SavePrefab(Mesh mesh)
        {
            var materials = new Material[MaterialPaths.Length];
            for (int i = 0; i < materials.Length; i++)
                materials[i] = AssetDatabase.LoadAssetAtPath<Material>(MaterialPaths[i]);

            bool isNew = !File.Exists(PrefabPath);
            var root = isNew ? new GameObject("Ship") : PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var filter = Ensure<MeshFilter>(root);
                var renderer = Ensure<MeshRenderer>(root);
                var visual = Ensure<ShipVisual>(root);

                filter.sharedMesh = mesh;
                renderer.sharedMaterials = materials;

                var so = new SerializedObject(visual);
                var list = so.FindProperty("materials");
                list.arraySize = materials.Length;
                for (int i = 0; i < materials.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                if (isNew) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // GetComponent w edytorze zwraca „fałszywy null”, więc nie używamy operatora ??
        static T Ensure<T>(GameObject go) where T : Component =>
            go.TryGetComponent(out T component) ? component : go.AddComponent<T>();

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
