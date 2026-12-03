using System;
using ToTheStars.Core.Player;
using ToTheStars.Core.Ship;
using ToTheStars.Core.Terrain;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using UnityEngine;

namespace ToTheStars.Runtime.Ship
{
    /// <summary>
    /// Wygląd statku: co klatkę stosuje pozę z <see cref="ShipPose"/> — unoszenie z bujaniem, przechył przy skręcie,
    /// moc świecenia silników. Zwykle siedzi na prefabie z gotowym modelem (Assets/Models/Ship/Ship.prefab);
    /// gdy MeshFilter jest pusty (np. w testach), buduje siatkę proceduralnie.
    /// Obiekt powinien być dzieckiem obiektu z <see cref="PlayerController"/> (ten ustawia pozycję i kierunek).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ShipVisual : MonoBehaviour
    {
        const int EngineSubmesh = 3;
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Kolejność: kadłub, akcent (skrzydła), kabina, silniki. Puste = materiały zastępcze.")]
        [SerializeField] Material[] materials = new Material[4];
        [SerializeField] float scale = 1f;

        [NonSerialized] readonly ShipVisualSettings fallbackSettings = new ShipVisualSettings();
        [NonSerialized] readonly MotionSettings fallbackMotion = new MotionSettings();

        TuningBinding tuning;
        PlayerController player;
        float bobPhase;
        MeshRenderer meshRenderer;
        MaterialPropertyBlock engineBlock;
        Mesh generatedMesh;
        float roll;
        float pitch;

        ShipVisualSettings Settings => tuning?.Current != null ? tuning.Current.ShipVisual : fallbackSettings;
        float MaxLateralSpeed => (tuning?.Current != null ? tuning.Current.Motion : fallbackMotion).maxLateralSpeed;

        public ShipMeshParts Parts { get; private set; }

        void Awake()
        {
            tuning = new TuningBinding(() => { });
            player = GetComponentInParent<PlayerController>();
            meshRenderer = GetComponent<MeshRenderer>();
            engineBlock = new MaterialPropertyBlock();
            BuildMesh();
            AssignMaterials();
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (generatedMesh != null) Destroy(generatedMesh);
        }

        void BuildMesh()
        {
            Parts = ShipMeshBuilder.Build(scale);
            var filter = GetComponent<MeshFilter>();
            if (filter.sharedMesh != null) return; // gotowy model (prefab) — nie podmieniamy

            generatedMesh = ShipMeshFactory.CreateMesh(Parts, "ProceduralShip");
            filter.sharedMesh = generatedMesh;
        }

        void AssignMaterials()
        {
            var current = meshRenderer.sharedMaterials;
            var assigned = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                if (materials != null && i < materials.Length && materials[i] != null) assigned[i] = materials[i];
                else if (current != null && i < current.Length && current[i] != null) assigned[i] = current[i];
                else assigned[i] = FallbackMaterial(i);
            }
            meshRenderer.sharedMaterials = assigned;
        }

        static Material FallbackMaterial(int index)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var colors = new[] // te same kolory co gotowy model (ModelPalette)
            {
                ToTheStars.Core.Game.ModelPalette.ShipHull.Base, ToTheStars.Core.Game.ModelPalette.ShipAccent.Base,
                ToTheStars.Core.Game.ModelPalette.ShipCanopy.Base, ToTheStars.Core.Game.ModelPalette.ShipEngine.Base
            };
            var m = new Material(shader) { name = $"ShipFallback_{index}", color = colors[index] };
            if (index == EngineSubmesh) m.EnableKeyword("_EMISSION");
            return m;
        }

        /// <summary>Jak szybko model po wybiciu obraca się w kierunek lotu (≈ 0,5 s do prawie pełnego wyrównania).</summary>
        const float FlightSettleSharpness = 4f;
        bool wasFrozen;
        Quaternion lastWorldRotation = Quaternion.identity;

        void LateUpdate()
        {
            var s = Settings;
            PlayerState state = player != null && player.IsReady ? player.State : default;

            bool frozen = player != null && player.IsFrozen;
            if (frozen)
            {
                // finał: kąt lotu niesie cały obiekt gracza (ustawiany w jednej klatce). Model w tej chwili zachowuje swój kąt
                // w świecie, a potem płynnie obraca się w kierunek lotu — bez skoku przy wybiciu.
                if (!wasFrozen && transform.parent != null)
                {
                    Vector3 e = (Quaternion.Inverse(transform.parent.rotation) * lastWorldRotation).eulerAngles;
                    pitch = Mathf.DeltaAngle(0f, e.x);
                    roll = Mathf.DeltaAngle(0f, e.z);
                }
                float k = 1f - Mathf.Exp(-FlightSettleSharpness * Time.deltaTime);
                pitch = Mathf.Lerp(pitch, 0f, k);
                roll = Mathf.Lerp(roll, 0f, k);
            }
            else
            {
                // przechył — wygładzony wykładniczo (niezależnie od FPS)
                float targetRoll = ShipPose.TargetRoll(state.VX, MaxLateralSpeed, s);
                roll = Mathf.Lerp(roll, targetRoll, 1f - Mathf.Exp(-s.bankSharpness * Time.deltaTime));

                // pochylenie dziobu wg toru lotu, z limitem (nurkowanie nie przewraca statku dziobem w dół)
                float targetPitch = ShipPose.TargetPitch(state.VY, state.VZ, s);
                pitch = Mathf.Lerp(pitch, targetPitch, 1f - Mathf.Exp(-s.pitchSharpness * Time.deltaTime));
            }
            wasFrozen = frozen;

            // bujanie: wolniej w menu (statek czeka), faza narasta płynnie — przejście do jazdy bez przeskoku
            bool inMenu = player != null && player.IsHeld;
            bobPhase = ShipPose.AdvanceBob(bobPhase, Time.deltaTime, ShipPose.BobFrequency(inMenu, s));
            transform.localPosition = new Vector3(0f, ShipPose.HoverOffsetAtPhase(bobPhase, state.Airborne, s), 0f);
            transform.localRotation = Quaternion.Euler(pitch, 0f, roll);
            lastWorldRotation = transform.rotation;

            float intensity = ShipPose.EngineIntensity(state.Speed, s);
            engineBlock.SetColor(EmissionColorId, s.engineColor * intensity);
            meshRenderer.SetPropertyBlock(engineBlock, EngineSubmesh);
        }
    }
}
