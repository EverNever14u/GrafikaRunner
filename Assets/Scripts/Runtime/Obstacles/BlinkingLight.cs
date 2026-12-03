using UnityEngine;

namespace ToTheStars.Runtime.Obstacles
{
    /// <summary>Migające światło ostrzegawcze: pulsuje emisją wskazanego submesha (bez kopiowania materiału).</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class BlinkingLight : MonoBehaviour
    {
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] int submesh = 2;
        [ColorUsage(false, true)] [SerializeField] Color color = new Color(1f, 0.15f, 0.05f) * 6f;
        [SerializeField] float frequency = 2f;
        [Range(0f, 1f)] [SerializeField] float minimum = 0.15f;

        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;
        float phase;

        /// <summary>Kolor pulsowania (HDR).</summary>
        public Color Emission => color;
        /// <summary>Najniższa jasność pulsowania (0–1).</summary>
        public float Minimum => minimum;

        public void Configure(int submeshIndex, Color emission, float hz)
        {
            submesh = submeshIndex;
            color = emission;
            frequency = hz;
        }

        public void Configure(int submeshIndex, Color emission, float hz, float minimumBrightness)
        {
            Configure(submeshIndex, emission, hz);
            minimum = Mathf.Clamp01(minimumBrightness);
        }

        void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            phase = Random.value * 10f; // przeciwnicy nie migają równo
        }

        void Update()
        {
            if (submesh >= meshRenderer.sharedMaterials.Length) return;
            float pulse = Mathf.Lerp(minimum, 1f, 0.5f + 0.5f * Mathf.Sin((Time.time + phase) * frequency * Mathf.PI * 2f));
            block.SetColor(EmissionColorId, color * pulse);
            meshRenderer.SetPropertyBlock(block, submesh);
        }
    }
}
