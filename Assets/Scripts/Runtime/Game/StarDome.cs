using ToTheStars.Core.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Kopuła gwiazd wokół kamery (<see cref="StarFieldBuilder"/>), wspólna dla nocy na starcie i finału.
    /// Shader bez mgły (ToTheStars/Unfogged) — gwiazdy leżą dalej niż koniec mgły.
    /// </summary>
    public class StarDome : MonoBehaviour
    {
        public const string ObjectName = "Stars";

        Material material;
        MeshRenderer meshRenderer;
        Camera cam;
        float alpha = -1f;

        public float Alpha => Mathf.Max(0f, alpha);
        public bool IsVisible => meshRenderer != null && meshRenderer.enabled;

        /// <summary>Aktywna kopuła (null, jeśli jeszcze nie powstała).</summary>
        public static StarDome Instance { get; private set; }

        /// <summary>Kopuła w scenie (tworzona przy pierwszym użyciu).</summary>
        public static StarDome Ensure(Camera camera, Material template, int count = 1500)
        {
            var existing = Instance;
            if (existing != null) return existing;

            var go = new GameObject(ObjectName);
            var dome = go.AddComponent<StarDome>();
            Instance = dome;
            dome.cam = camera;
            float radius = camera != null ? camera.farClipPlane * 0.85f : 800f;
            go.AddComponent<MeshFilter>().sharedMesh =
                MeshDataConverter.ToMesh(StarFieldBuilder.Build(count, radius, radius * 0.0028f, 7), "Stars");
            dome.meshRenderer = go.AddComponent<MeshRenderer>();
            dome.material = template != null ? new Material(template) : CreateMaterial();
            dome.meshRenderer.sharedMaterial = dome.material;
            dome.meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            dome.meshRenderer.receiveShadows = false;
            dome.SetAlpha(0f);
            return dome;
        }

        public static Material CreateMaterial()
        {
            var shader = Shader.Find("ToTheStars/Unfogged");
            if (shader != null) return new Material(shader) { name = "Stars (runtime)" };
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Stars (runtime)" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        public void SetAlpha(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, alpha)) return;
            alpha = value;
            var c = Color.white;
            c.a = value;
            material.SetColor("_BaseColor", c);
            material.color = c;
            meshRenderer.enabled = value > 0.001f;
        }

        void LateUpdate()
        {
            if (cam != null) transform.position = cam.transform.position;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (Instance == this) Instance = null;
        }
    }
}
