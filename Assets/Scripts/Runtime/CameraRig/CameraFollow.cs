using System;
using ToTheStars.Core.CameraRig;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.CameraRig
{
    /// <summary>
    /// Humble Object: logika kamery jest w <see cref="CameraRigModel"/> (sprężyna, zoom i FOV od prędkości).
    /// Ten komponent tylko podaje pozycję i prędkość gracza oraz ustawia transform i FOV kamery.
    /// Ustawienia kamery pochodzą z aktywnego <see cref="GameTuning"/> (zmiany wartości działają na żywo).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] TerrainGenerator terrain;

        [NonSerialized] readonly CameraRigSettings fallbackSettings = new CameraRigSettings();
        TuningBinding tuning;
        CameraRigSettings rigSettings;
        CameraRigModel rig;

        public CameraRigSettings Settings => tuning?.Current != null ? tuning.Current.Camera : fallbackSettings;

        // ekran startowy → jazda: ujęcie menu zapamiętane w chwili startu i płynne przejście do kamery zza pleców
        bool inMenuShot;
        float sinceStart = float.MaxValue;
        Vector3 menuPosition;
        Quaternion menuRotation;
        float menuFovAtStart;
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
            tuning = new TuningBinding(OnTuningChanged);
            CreateRig();
        }

        void CreateRig()
        {
            rigSettings = Settings;
            rig = new CameraRigModel(rigSettings);
            initialized = false;
        }

        void OnTuningChanged()
        {
            // ten sam obiekt ustawień → model czyta nowe wartości sam; nowy preset → nowy model
            if (Settings != rigSettings) CreateRig();
        }

        Func<float, float, float> ground;

        void Start()
        {
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            if (terrain == null) return;
            terrain.Generated += OnTerrainGenerated;
            ground = terrain.Surface != null ? terrain.Surface.Height : null;
        }

        void OnDestroy()
        {
            tuning?.Dispose();
            if (terrain != null) terrain.Generated -= OnTerrainGenerated;
        }

        void OnTerrainGenerated(TerrainGenerator generator)
        {
            ground = generator.Surface.Height;
            initialized = false;
        }

        Transform watched;
        float watchSharpness;

        /// <summary>Finał: kamera przestaje jechać za statkiem, zostaje w miejscu i płynnie obraca się za celem.</summary>
        public void Watch(Transform t, float sharpness = 4f)
        {
            watched = t;
            watchSharpness = sharpness;
        }

        public bool IsWatching => watched != null;

        void LateUpdate()
        {
            if (watched != null)
            {
                var look = Quaternion.LookRotation(watched.position - transform.position, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-watchSharpness * Time.deltaTime));
                return;
            }
            if (target == null) return;
            if (player == null || player.transform != target) player = target.GetComponent<PlayerController>();

            float dt = Time.deltaTime;
            var s = Settings;

            // ekran startowy: ujęcie z boku i od dołu (statek stoi)
            if (player != null && player.IsHeld)
            {
                float groundY = ground != null ? ground(target.position.x, target.position.z) : target.position.y;
                menuPosition = MenuCameraShot.Position(target.position, groundY, s);
                menuRotation = Quaternion.LookRotation(MenuCameraShot.LookPoint(target.position, s) - menuPosition, Vector3.up);
                menuFovAtStart = s.menuFov;
                transform.SetPositionAndRotation(menuPosition, menuRotation);
                cam.fieldOfView = s.menuFov;
                inMenuShot = true;
                initialized = false; // po starcie kamera zza pleców ustawi się od razu na swoim miejscu
                lastTargetPosition = target.position;
                return;
            }
            if (inMenuShot)
            {
                inMenuShot = false;
                sinceStart = 0f;
            }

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

            // tuż po starcie: płynny przelot z ujęcia menu za statek
            float blend = 1f;
            if (sinceStart < float.MaxValue)
            {
                blend = MenuCameraShot.Blend(sinceStart, s);
                sinceStart = blend >= 1f ? float.MaxValue : sinceStart + dt;
            }
            if (blend < 1f)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(menuPosition, rig.Position, blend),
                    Quaternion.Slerp(menuRotation, rig.Rotation, blend));
                cam.fieldOfView = Mathf.Lerp(menuFovAtStart, rig.Fov, blend);
            }
            else
            {
                transform.SetPositionAndRotation(rig.Position, rig.Rotation);
                cam.fieldOfView = rig.Fov;
            }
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
