using ToTheStars.Core.CameraRig;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.CameraRig
{
    /// <summary>
    /// Humble Object: logika kamery jest w <see cref="CameraRigModel"/> (sprężyna, zoom i FOV od prędkości).
    /// Ten komponent tylko podaje pozycję i prędkość gracza oraz ustawia transform i FOV kamery.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] TerrainGenerator terrain;
        [SerializeField] CameraRigSettings settings = new CameraRigSettings();

        CameraRigModel rig;
        Camera cam;
        PlayerController player;
        Vector3 lastTargetPosition;
        bool initialized;

        public CameraRigModel Rig => rig;

        public void SetTarget(Transform t)
        {
            target = t;
            initialized = false;
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            rig = new CameraRigModel(settings);
        }

        System.Func<float, float, float> ground;

        void Start()
        {
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            if (terrain == null) return;
            terrain.Generated += OnTerrainGenerated;
            ground = terrain.Surface != null ? terrain.Surface.Height : null;
        }

        void OnDestroy()
        {
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
        }

        void OnTerrainGenerated(TerrainGenerator generator)
        {
            ground = generator.Surface.Height;
            initialized = false;
        }

        void LateUpdate()
        {
            if (target == null) return;
            if (player == null || player.transform != target) player = target.GetComponent<PlayerController>();

            float dt = Time.deltaTime;
            float speed = TargetSpeed(dt);

            if (!initialized)
            {
                rig.Reset(target.position, speed, ground);
                initialized = true;
            }
            else
            {
                rig.Step(target.position, speed, dt, ground);
            }

            transform.SetPositionAndRotation(rig.Position, rig.Rotation);
            cam.fieldOfView = rig.Fov;
            lastTargetPosition = target.position;
        }

        float TargetSpeed(float dt)
        {
            if (player != null && player.IsReady) return player.State.Speed;
            if (!initialized || dt <= 0f) return 0f;
            return (target.position - lastTargetPosition).magnitude / dt;
        }
    }
}
