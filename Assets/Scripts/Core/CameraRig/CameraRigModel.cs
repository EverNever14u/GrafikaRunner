using System;
using UnityEngine;

namespace ToTheStars.Core.CameraRig
{
    [Serializable]
    public class CameraRigSettings
    {
        [Header("Dystans i wysokość (rosną z prędkością)")]
        public float baseDistance = 11f;
        public float distancePerSpeed = 0.08f;
        public float maxDistance = 16f;
        public float baseHeight = 4.5f;
        public float heightPerSpeed = 0.02f;
        public float maxHeight = 6f;

        [Header("Podążanie")]
        [Tooltip("Jaką część przesunięcia gracza w bok kamera powtarza (1 = dokładnie za graczem).")]
        [Range(0f, 1f)] public float lateralFollow = 0.9f;
        [Tooltip("Czas wygładzania pozycji kamery (x, y) [s].")]
        public float positionSmoothTime = 0.25f;
        public float lookAhead = 8f;
        public float lookHeight = 1f;
        [Tooltip("Czas wygładzania punktu, na który patrzy kamera [s].")]
        public float lookSmoothTime = 0.15f;

        [Header("Pole widzenia (rośnie z prędkością)")]
        public float baseFov = 60f;
        public float fovPerSpeed = 0.25f;
        public float maxFov = 80f;
        [Tooltip("Czas wygładzania prędkości używanej do zoomu/FOV [s].")]
        public float speedSmoothTime = 0.5f;

        [Header("Teren")]
        public float minClearance = 1.5f;

        [Header("Ekran startowy: ujęcie z boku i od dołu")]
        [Tooltip("Jak daleko w bok od statku stoi kamera [m].")]
        public float menuSide = 8f;
        [Tooltip("O ile przed statkiem [m] (widać dziób).")]
        public float menuForward = 3f;
        [Tooltip("Wysokość kamery nad piaskiem [m] — nisko, patrzy na statek od dołu.")]
        public float menuHeightAboveGround = 0.2f;
        [Tooltip("Punkt patrzenia: tyle metrów nad środkiem statku.")]
        public float menuLookHeight = 0.9f;
        [Tooltip("...i tyle metrów przed dziobem — statek ląduje w lewej części kadru, dziobem w stronę przycisków menu.")]
        public float menuLookAhead = 3f;
        public float menuFov = 45f;
        [Tooltip("Ile sekund po starcie kamera przelatuje z ujęcia menu za statek.")]
        public float menuTransitionTime = 1.8f;
    }

    /// <summary>
    /// Ujęcie ekranu startowego: kamera nisko przy piasku, z boku i lekko przed statkiem, patrzy na niego od dołu.
    /// Po starcie płynne przejście (smootherstep) do zwykłej kamery zza pleców.
    /// </summary>
    public static class MenuCameraShot
    {
        public static Vector3 Position(Vector3 ship, float groundHeight, CameraRigSettings s)
        {
            float y = groundHeight + Mathf.Max(0.05f, s.menuHeightAboveGround);
            return new Vector3(ship.x + s.menuSide, y, ship.z + s.menuForward);
        }

        public static Vector3 LookPoint(Vector3 ship, CameraRigSettings s) =>
            ship + Vector3.up * s.menuLookHeight + Vector3.forward * s.menuLookAhead;

        /// <summary>0 = ujęcie menu, 1 = kamera zza pleców; <paramref name="elapsed"/> — sekundy od startu.</summary>
        public static float Blend(float elapsed, CameraRigSettings s)
        {
            if (s.menuTransitionTime <= 0f) return 1f;
            float t = Mathf.Clamp01(elapsed / s.menuTransitionTime);
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }
    }

    /// <summary>
    /// Model kamery zza pleców — czysta logika, testowalna bez sceny.
    /// Pozycja (x, y) i punkt patrzenia podążają za celem po krytycznie tłumionej sprężynie
    /// (prędkość kamery zmienia się w sposób ciągły → brak szarpnięć, gdy gracz przestaje skręcać).
    /// Oś z jest sztywna (kamera nie „odjeżdża” przy dużej prędkości), a dystans/FOV rosną płynnie z prędkością.
    /// </summary>
    public class CameraRigModel
    {
        readonly CameraRigSettings s;

        Vector3 position, velocity;
        Vector3 look, lookVelocity;
        float smoothedSpeed, speedVelocity;

        public Vector3 Position => position;
        public Vector3 Velocity => velocity;
        public Vector3 LookPoint => look;
        public Vector3 Forward => (look - position).normalized;
        public Quaternion Rotation => Quaternion.LookRotation(Forward, Vector3.up);
        public float Distance => Mathf.Min(s.baseDistance + s.distancePerSpeed * smoothedSpeed, s.maxDistance);
        public float Height => Mathf.Min(s.baseHeight + s.heightPerSpeed * smoothedSpeed, s.maxHeight);
        public float Fov => Mathf.Min(s.baseFov + s.fovPerSpeed * smoothedSpeed, s.maxFov);

        public CameraRigModel(CameraRigSettings settings)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Ustawia kamerę od razu w docelowym miejscu (start gry, restart).</summary>
        public void Reset(Vector3 target, float speed, Func<float, float, float> groundHeight = null)
        {
            smoothedSpeed = Mathf.Max(0f, speed);
            speedVelocity = 0f;
            position = DesiredPosition(target, groundHeight);
            velocity = Vector3.zero;
            look = DesiredLook(target);
            lookVelocity = Vector3.zero;
        }

        public void Step(Vector3 target, float speed, float dt, Func<float, float, float> groundHeight = null)
        {
            if (dt <= 0f) return;

            smoothedSpeed = SmoothDamp(smoothedSpeed, Mathf.Max(0f, speed), ref speedVelocity, s.speedSmoothTime, dt);

            Vector3 desired = DesiredPosition(target, groundHeight);
            float x = SmoothDamp(position.x, desired.x, ref velocity.x, s.positionSmoothTime, dt);
            float y = SmoothDamp(position.y, desired.y, ref velocity.y, s.positionSmoothTime, dt);
            float z = desired.z;
            velocity.z = (z - position.z) / dt;

            // twarde zabezpieczenie: kamera nigdy pod terenem
            if (groundHeight != null)
            {
                float minY = groundHeight(x, z) + s.minClearance;
                if (y < minY) { y = minY; if (velocity.y < 0f) velocity.y = 0f; }
            }
            position = new Vector3(x, y, z);

            Vector3 desiredLook = DesiredLook(target);
            look = new Vector3(
                SmoothDamp(look.x, desiredLook.x, ref lookVelocity.x, s.lookSmoothTime, dt),
                SmoothDamp(look.y, desiredLook.y, ref lookVelocity.y, s.lookSmoothTime, dt),
                desiredLook.z);
        }

        Vector3 DesiredPosition(Vector3 target, Func<float, float, float> groundHeight)
        {
            var desired = new Vector3(target.x * s.lateralFollow, target.y + Height, target.z - Distance);
            if (groundHeight != null)
                desired.y = Mathf.Max(desired.y, groundHeight(desired.x, desired.z) + s.minClearance);
            return desired;
        }

        Vector3 DesiredLook(Vector3 target) =>
            target + Vector3.forward * s.lookAhead + Vector3.up * s.lookHeight;

        /// <summary>
        /// Krytycznie tłumiona sprężyna (przybliżenie rozwiązania dokładnego, jak Mathf.SmoothDamp, bez limitu prędkości).
        /// Stabilna dla dowolnego dt i niezależna od FPS.
        /// </summary>
        static float SmoothDamp(float current, float target, ref float currentVelocity, float smoothTime, float dt)
        {
            smoothTime = Mathf.Max(0.0001f, smoothTime);
            float omega = 2f / smoothTime;
            float x = omega * dt;
            float exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target;
            float temp = (currentVelocity + omega * change) * dt;
            currentVelocity = (currentVelocity - omega * temp) * exp;
            return target + (change + temp) * exp;
        }
    }
}
