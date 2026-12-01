using ToTheStars.Runtime.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.CameraRig
{
    /// <summary>
    /// Kamera zza pleców gracza. Oś Z śledzona sztywno (brak „odjeżdżania” przy dużej prędkości),
    /// X i Y wygładzane. Kamera nigdy nie schodzi pod teren (wydma za graczem).
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] TerrainGenerator terrain;
        [SerializeField] float distance = 11f;
        [SerializeField] float height = 4.5f;
        [SerializeField] float lookAhead = 8f;
        [SerializeField] float lookHeight = 1f;
        [Range(0f, 1f)]
        [SerializeField] float lateralFollow = 0.85f;
        [SerializeField] float smoothTime = 0.2f;
        [SerializeField] float minClearance = 1.5f;

        Vector3 velocity;

        public void SetTarget(Transform t) => target = t;

        void Start()
        {
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            if (target != null) transform.position = Desired();
        }

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = Desired();
            Vector3 current = transform.position;
            float x = Mathf.SmoothDamp(current.x, desired.x, ref velocity.x, smoothTime);
            float y = Mathf.SmoothDamp(current.y, desired.y, ref velocity.y, smoothTime);
            transform.position = new Vector3(x, y, desired.z);

            Vector3 lookPoint = target.position + Vector3.forward * lookAhead + Vector3.up * lookHeight;
            transform.rotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
        }

        Vector3 Desired()
        {
            Vector3 t = target.position;
            var desired = new Vector3(t.x * lateralFollow, t.y + height, t.z - distance);
            if (terrain != null && terrain.Surface != null)
            {
                float ground = terrain.Surface.Height(desired.x, desired.z);
                desired.y = Mathf.Max(desired.y, ground + minClearance);
            }
            return desired;
        }
    }
}
