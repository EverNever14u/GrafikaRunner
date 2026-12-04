using System.IO;
using ToTheStars.Runtime.Game;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Oprawa (Etap 9) w otwartej scenie gry: materiały (niebo, gwiazdy, pył, smugi), postprocessing URP (Volume + profil),
    /// komponent DayCycleDirector na GameFlow i efekty statku (Dust, EngineTrail_L/R) jako zwykłe obiekty.
    /// Istniejące elementy nie są nadpisywane — można je potem stroić w edytorze.
    /// </summary>
    public static class VisualsSetup
    {
        const string Materials = "Assets/Materials";
        const string ProfilePath = "Assets/Settings/PostProcessProfile.asset";

        [MenuItem("Tools/To The Stars/Setup Visuals")]
        public static void Setup()
        {
            var director = Object.FindFirstObjectByType<FinaleDirector>();
            var player = Object.FindFirstObjectByType<PlayerController>();
            if (director == null || player == null)
            {
                Debug.LogError("Setup Visuals: open the Game scene (needs GameFlow and PlayerShip).");
                return;
            }

            var stars = Material("Stars", "ToTheStars/Unfogged", m => m.SetColor("_BaseColor", Color.white), forceShader: true);
            var skyMat = Material("Sky", DayCycleDirector.SkyShaderName, null, forceShader: true);
            var dot = SoftDotTexture();
            var dust = Material("SandDust", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                Transparent(m, additive: false);
                m.SetTexture("_BaseMap", dot);
                m.SetColor("_BaseColor", Color.white);
            });
            var trail = Material("EngineTrail", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                Transparent(m, additive: true);
                m.SetTexture("_BaseMap", dot);
                m.SetColor("_BaseColor", new Color(2.5f, 2.5f, 2.5f, 1f)); // HDR → bloom
            });

            // GameFlow: cykl dnia, niebo, gwiazdy
            var flow = director.gameObject;
            var day = Ensure<DayCycleDirector>(flow);
            Set(day, "player", player);
            Set(day, "starsMaterial", stars);
            Set(day, "skyMaterial", skyMat);
            RenderSettings.skybox = skyMat; // podgląd w edytorze; w grze DayCycleDirector ustawia kopię
            Set(day, "targetCamera", Camera.main);
            Set(day, "sun", RenderSettings.sun != null ? RenderSettings.sun : FindDirectional());
            Set(director, "starsMaterial", stars);

            // statek: pył i smugi
            var effects = Ensure<ShipEffects>(player.gameObject);
            var sand = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Sand.mat");
            if (sand != null) Set(effects, "sandMaterial", sand); // pył w kolorze piasku
            if (effects.Dust == null)
            {
                var model = player.GetComponentInChildren<ShipVisual>();
                effects.BuildDefault(model != null ? model.transform : player.transform, dust, trail);
                EditorUtility.SetDirty(effects);
            }

            // statek: efekt teleportu (iskry + odcisk) — tylko jeśli go brakuje
            var teleport = Ensure<TeleportEffect>(player.gameObject);
            if (teleport.Sparks == null)
            {
                var hologram = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/DashHologram.mat");
                teleport.BuildDefault(trail, hologram); // iskry: addytywny, miękki punkt HDR (jak smugi silników) → bloom
                EditorUtility.SetDirty(teleport);
            }

            // wiatr: piasek zwiewany z grzbietów i strużki przy ziemi — tylko jeśli go brakuje
            if (Object.FindFirstObjectByType<WindSandEffect>(FindObjectsInactive.Include) == null)
            {
                var windGo = new GameObject("WindSand");
                Undo.RegisterCreatedObjectUndo(windGo, "Setup Visuals");
                var windSand = windGo.AddComponent<WindSandEffect>();
                windSand.Bind(Object.FindFirstObjectByType<ToTheStars.Runtime.Terrain.TerrainGenerator>(), player);
                windSand.BuildDefault(dust);
                EditorUtility.SetDirty(windSand);
            }

            SetupPostProcessing();

            EditorSceneManager.MarkSceneDirty(flow.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Visuals set up: day cycle, sky, ship effects, post-processing.");
        }

        static void SetupPostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);

                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.9f);
                bloom.scatter.Override(0.65f);
                var tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.Neutral);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.22f);
                vignette.smoothness.Override(0.45f);
                var colors = profile.Add<ColorAdjustments>(true);
                colors.saturation.Override(10f);
                colors.contrast.Override(8f);
                foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
                EditorUtility.SetDirty(profile);
            }

            ApplyLook(profile);

            var volume = Object.FindFirstObjectByType<Volume>();
            if (volume == null)
            {
                var go = new GameObject("PostProcess");
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
            }
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(volume);

            var cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out UniversalAdditionalCameraData data))
            {
                data.renderPostProcessing = true;
                EditorUtility.SetDirty(data);
            }
        }

        /// <summary>
        /// Wygląd z postprocessingu (Etap 9c, krok 5): filmowe ACES, bloom łapiący słońce HDR (a nie piasek), korekcja w HDR
        /// i split toning — chłodne, turkusowe cienie i ciepłe światła (paleta „Journey”). Wartości nadpisywane przy każdym uruchomieniu.
        /// </summary>
        static void ApplyLook(VolumeProfile profile)
        {
            T Ensure<T>() where T : VolumeComponent
            {
                if (!profile.TryGet(out T c))
                {
                    c = profile.Add<T>(true);
                    AssetDatabase.AddObjectToAsset(c, profile);
                }
                c.active = true;
                return c;
            }

            var tone = Ensure<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = Ensure<Bloom>();
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(0.8f);
            bloom.scatter.Override(0.7f);

            var colors = Ensure<ColorAdjustments>();
            colors.postExposure.Override(0.4f); // ACES przyciemnia średnie tony
            colors.contrast.Override(4f);
            colors.saturation.Override(8f);

            // szarość 0.5 = brak zmiany; delikatne odchylenie, bo o wschodzie (dużo cieni) mocny odcień robił granatowy obraz
            var split = Ensure<SplitToning>();
            split.shadows.Override(new Color(0.46f, 0.52f, 0.56f));    // lekko turkusowe cienie
            split.highlights.Override(new Color(0.58f, 0.52f, 0.45f)); // ciepłe światła
            split.balance.Override(0f);

            foreach (var c in profile.components) EditorUtility.SetDirty(c);
            EditorUtility.SetDirty(profile);

            // mgła w buildzie: tryb „Custom” zostawia warianty shaderów z mgłą liniową (przy „Automatic” Unity je wycinało,
            // bo w scenie mgła jest wyłączona, a włączamy ją z kodu); dodatkowo mgła liniowa włączona w scenie
            var graphics = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            graphics.FindProperty("m_FogStripping").intValue = 1;
            graphics.FindProperty("m_FogKeepLinear").boolValue = true;
            graphics.ApplyModifiedProperties();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;

            // ostrzejsze cienie na PC (zmiana ostrości między kaskadami mniej widoczna)
            var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pc != null && pc.mainLightShadowmapResolution < 4096)
            {
                pc.mainLightShadowmapResolution = 4096;
                EditorUtility.SetDirty(pc);
            }

            // korekcja kolorów w HDR (z ACES) — we wszystkich zasobach URP projektu
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null || asset.colorGradingMode == ColorGradingMode.HighDynamicRange) continue;
                asset.colorGradingMode = ColorGradingMode.HighDynamicRange;
                EditorUtility.SetDirty(asset);
            }
        }

        static Material Material(string name, string shaderName, System.Action<Material> configure, bool forceShader = false)
        {
            string path = $"{Materials}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
            {
                if (forceShader && m.shader.name != shaderName)
                {
                    m.shader = Shader.Find(shaderName);
                    configure?.Invoke(m);
                    EditorUtility.SetDirty(m);
                }
                return m;
            }
            m = new Material(Shader.Find(shaderName)) { name = name };
            configure?.Invoke(m);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Transparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>Miękka kropka (gradient radialny) — tekstura cząsteczek pyłu i smug.</summary>
        static Texture2D SoftDotTexture()
        {
            const string path = "Assets/Textures/SoftDot.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Light FindDirectional()
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) return l;
            return null;
        }

        static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogWarning($"{target.GetType().Name}.{property} not found"); return; }
            if (p.objectReferenceValue == null || p.objectReferenceValue != value)
            {
                p.objectReferenceValue = value;
                so.ApplyModifiedProperties();
            }
        }

        static T Ensure<T>(GameObject go) where T : Component =>
            go.TryGetComponent(out T component) ? component : go.AddComponent<T>();
    }
}
