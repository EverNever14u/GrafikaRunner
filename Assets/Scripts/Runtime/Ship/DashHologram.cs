using ToTheStars.Core.Player;
using ToTheStars.Runtime.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime.Ship
{
    /// <summary>
    /// Hologramy podglądu dasha (teleportu): przy trzymanym Shift po obu stronach statku pojawiają się półprzezroczyste kopie modelu
    /// dokładnie tam, gdzie statek pojawi się po teleporcie w lewo / w prawo (<see cref="PlayerController.PredictDash"/> — ten sam model ruchu co gra).
    /// Kolor: turkus = można się teleportować, czerwony = dash zużyty (ładuje się) albo w miejscu docelowym jest przeszkoda.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class DashHologram : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Materiał hologramu (shader ToTheStars/Hologram — widoczny także przez przeszkody). Puste = tworzony w locie.")]
        [SerializeField] Material hologramMaterial;
        [Tooltip("Turkus = droga wolna. Niska przezroczystość — subtelny duch, nie zasłania toru.")]
        [SerializeField] Color clearColor = new Color(0.35f, 0.95f, 1f, 0.2f);
        [SerializeField] Color blockedColor = new Color(1f, 0.18f, 0.12f, 0.26f);
        [Tooltip("Szybkość pojawiania się / znikania [1/s].")]
        [SerializeField] float fadeSpeed = 10f;
        [Tooltip("Jak długo po teleporcie hologramy są ukryte, gdy gracz wciąż trzyma Shift [s].")]
        [SerializeField, Min(0f)] float hideAfterDash = DashPreviewRule.HideAfterDash;

        PlayerController player;
        MeshFilter shipFilter;
        Hologram left, right;
        float visibility;

        public Transform Left => left.Transform;
        public Transform Right => right.Transform;
        public bool IsVisible => visibility > 0.01f;
        public bool DashReady { get; private set; }
        public bool LeftBlocked => left.Blocked;
        public bool RightBlocked => right.Blocked;
        /// <summary>Czerwony hologram = teleport teraz nie wchodzi w grę (dash zużyty / ładuje się albo w miejscu docelowym jest przeszkoda).</summary>
        public bool LeftIsRed => IsRed(left);
        public bool RightIsRed => IsRed(right);

        bool IsRed(Hologram h) => h.Blocked || !DashReady;
        /// <summary>Przezroczystość hologramu przy wolnej drodze (do testów i debugowania).</summary>
        public float CurrentAlpha { get; private set; }
        /// <summary>Przezroczystość czerwonego hologramu (w pełni widocznego).</summary>
        public float BlockedAlpha => blockedColor.a;

        class Hologram
        {
            public Transform Transform;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public Material Material;
            public bool Blocked;
        }

        void Awake()
        {
            player = GetComponent<PlayerController>();
            left = Create("DashHologram_Left");
            right = Create("DashHologram_Right");
        }

        void OnDestroy()
        {
            foreach (var h in new[] { left, right })
            {
                if (h == null) continue;
                if (h.Transform != null) Destroy(h.Transform.gameObject);
                if (h.Material != null) Destroy(h.Material);
            }
        }

        Hologram Create(string objectName)
        {
            var go = new GameObject(objectName);
            var h = new Hologram { Transform = go.transform, Filter = go.AddComponent<MeshFilter>(), Renderer = go.AddComponent<MeshRenderer>() };
            h.Material = hologramMaterial != null ? new Material(hologramMaterial) : CreateMaterial();
            h.Renderer.shadowCastingMode = ShadowCastingMode.Off;
            h.Renderer.receiveShadows = false;
            h.Renderer.enabled = false;
            return h;
        }

        static Material CreateMaterial()
        {
            var custom = Shader.Find("ToTheStars/Hologram");
            if (custom != null && custom.isSupported) return new Material(custom) { name = "DashHologram (runtime)" };
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = "DashHologram (runtime)" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        void LateUpdate()
        {
            // nie w menu (statek czeka), nie po zderzeniu / w finale, i nie przez chwilę po teleporcie (Shift wciąż trzymany)
            bool wanted = DashPreviewRule.ShouldShow(player.DashPreviewHeld, player.IsReady, player.IsHeld, player.IsCrashed,
                player.IsFrozen, player.TimeSinceDash, hideAfterDash);
            if (player.TimeSinceDash < hideAfterDash) visibility = 0f; // po teleporcie znikają od razu, bez wygaszania
            visibility = Mathf.MoveTowards(visibility, wanted ? 1f : 0f, fadeSpeed * Time.deltaTime);
            DashReady = player.IsReady && player.DashReady;
            CurrentAlpha = clearColor.a * visibility;

            if (!IsVisible || !player.IsReady)
            {
                left.Renderer.enabled = right.Renderer.enabled = false;
                return;
            }

            if (shipFilter == null)
            {
                var visual = GetComponentInChildren<ShipVisual>();
                if (visual != null) shipFilter = visual.GetComponent<MeshFilter>();
            }

            Place(left, -1);
            Place(right, 1);
        }

        void Place(Hologram h, int direction)
        {
            var state = player.State;
            var prediction = player.PredictDash(direction);
            h.Blocked = prediction.Blocked;

            // przesunięcie względem bieżącego (interpolowanego) położenia statku — hologram porusza się płynnie razem z nim
            var offset = new Vector3(prediction.End.X - state.X, prediction.End.Y - state.Y, prediction.End.Z - state.Z);
            Transform source = shipFilter != null ? shipFilter.transform : transform;
            h.Transform.SetPositionAndRotation(source.position + offset, transform.rotation);
            h.Transform.localScale = source.lossyScale;

            var mesh = shipFilter != null ? shipFilter.sharedMesh : null;
            if (h.Filter.sharedMesh != mesh)
            {
                h.Filter.sharedMesh = mesh;
                int count = mesh != null ? Mathf.Max(1, mesh.subMeshCount) : 1;
                var materials = new Material[count];
                for (int i = 0; i < count; i++) materials[i] = h.Material;
                h.Renderer.sharedMaterials = materials;
            }

            var color = IsRed(h) ? blockedColor : clearColor;
            color.a *= visibility;
            h.Material.SetColor(BaseColorId, color);
            h.Material.color = color;
            h.Renderer.enabled = mesh != null;
        }
    }
}
