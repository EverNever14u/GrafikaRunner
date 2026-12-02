using System.IO;
using ToTheStars.Core.Obstacles;
using ToTheStars.Runtime;
using ToTheStars.Runtime.Obstacles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Wypieka modele przeciwników (<see cref="EnemyMeshBuilder"/>) do zwykłych modeli w projekcie:
    /// <c>Assets/Models/Enemies/Drone.prefab</c>, <c>Crawler.prefab</c>, <c>DroneShadow.prefab</c> (+ siatki .asset i .obj).
    /// Crawler jest znormalizowany (promień 1) — <c>ObstacleSpawner</c> skaluje go; dron z blokiem jest w metrach (domyślny preset),
    /// a spawner podmienia jego siatkę na dopasowaną do aktualnego presetu.
    /// </summary>
    public static class EnemyModelBaker
    {
        public const string Folder = "Assets/Models/Enemies";

        [MenuItem("Tools/To The Stars/Bake Enemy Models")]
        public static void Bake()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Models", "Enemies");

            var body = LitMaterial("EnemyBody", new Color(0.17f, 0.19f, 0.23f), 0.55f);
            var accent = LitMaterial("EnemyAccent", new Color(1f, 0.72f, 0.08f), 0.3f);
            // drony w innym kolorze niż naziemne crawlery — rozpoznawalne z daleka na tle piasku
            var droneBody = LitMaterial("DroneBody", new Color(0.08f, 0.62f, 0.72f), 0.6f);
            var droneLight = EmissiveMaterial("EnemyLightRed", new Color(1f, 0.12f, 0.05f));
            var crawlerLight = EmissiveMaterial("EnemyLightOrange", new Color(1f, 0.45f, 0.05f));
            var shadow = ShadowMaterial();

            var defaults = new EncounterSettings();
            var droneParts = EnemyMeshBuilder.HaulerDrone(defaults.drones.radius, defaults.drones.visualScale,
                defaults.drones.blockLength, defaults.drones.cableLength);
            var crawlerParts = EnemyMeshBuilder.Crawler(1f, defaults.crawlers.height / defaults.crawlers.radius);
            var shadowDisc = EnemyMeshBuilder.ShadowDisc(1f, 20);

            var droneMesh = SaveMesh(MeshDataConverter.ToMesh(droneParts, "DroneMesh"), $"{Folder}/DroneMesh.asset");
            var crawlerMesh = SaveMesh(MeshDataConverter.ToMesh(crawlerParts, "CrawlerMesh"), $"{Folder}/CrawlerMesh.asset");
            var shadowMesh = SaveMesh(MeshDataConverter.ToMesh(shadowDisc, "DroneShadowMesh"), $"{Folder}/DroneShadowMesh.asset");
            File.WriteAllText($"{Folder}/Drone.obj", Core.Ship.ObjExporter.Export("Drone", droneParts, EnemyMeshBuilder.PartNames));
            File.WriteAllText($"{Folder}/Crawler.obj", Core.Ship.ObjExporter.Export("Crawler", crawlerParts, EnemyMeshBuilder.PartNames));

            SavePrefab($"{Folder}/Drone.prefab", droneMesh, new[] { droneBody, accent, droneLight },
                go => Ensure<BlinkingLight>(go).Configure(2, new Color(1f, 0.12f, 0.05f) * 6f, 2.5f));
            SavePrefab($"{Folder}/Crawler.prefab", crawlerMesh, new[] { body, accent, crawlerLight },
                go => Ensure<BlinkingLight>(go).Configure(2, new Color(1f, 0.45f, 0.05f) * 6f, 1.5f));
            SavePrefab($"{Folder}/DroneShadow.prefab", shadowMesh, new[] { shadow }, go =>
            {
                var r = go.GetComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Enemy models baked in {Folder}");
        }

        static Material LitMaterial(string name, Color color, float smoothness)
        {
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material EmissiveMaterial(string name, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color * 0.5f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 4f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Półprzezroczysty czarny (URP Unlit, Transparent) — cień drona na piasku.</summary>
        static Material ShadowMaterial()
        {
            const string path = "Assets/Materials/DroneShadow.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.38f));
            m.SetFloat("_Surface", 1f);   // Transparent
            m.SetFloat("_Blend", 0f);     // Alpha
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, path);
            return m;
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

        static void SavePrefab(string path, Mesh mesh, Material[] materials, System.Action<GameObject> configure)
        {
            bool isNew = !File.Exists(path);
            var root = isNew ? new GameObject(Path.GetFileNameWithoutExtension(path)) : PrefabUtility.LoadPrefabContents(path);
            try
            {
                Ensure<MeshFilter>(root).sharedMesh = mesh;
                Ensure<MeshRenderer>(root).sharedMaterials = materials;
                configure?.Invoke(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (isNew) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static T Ensure<T>(GameObject go) where T : Component =>
            go.TryGetComponent(out T component) ? component : go.AddComponent<T>();
    }
}
