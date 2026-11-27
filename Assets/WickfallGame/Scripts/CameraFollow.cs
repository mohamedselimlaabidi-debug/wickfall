using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>Smooth follow camera, clamped to the level bounds.</summary>
    [DefaultExecutionOrder(100)]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothing = 8f;
        public Vector2 offset = new Vector2(0f, 0.5f);
        public Vector2 boundsMin = new Vector2(0f, 0f);
        public Vector2 boundsMax = new Vector2(56f, 32f);

        Camera cam;

        void Awake() { cam = GetComponent<Camera>(); }

        void Start() { Snap(); }

        public void Snap()
        {
            if (target == null) return;
            Vector3 p = Clamp(target.position);
            transform.position = p;
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = Clamp(target.position);
            float t = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
        }

        Vector3 Clamp(Vector3 targetPos)
        {
            float x = targetPos.x + offset.x;
            float y = targetPos.y + offset.y;
            if (cam != null && cam.orthographic)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;
                x = boundsMax.x - boundsMin.x > halfW * 2f ? Mathf.Clamp(x, boundsMin.x + halfW, boundsMax.x - halfW) : (boundsMin.x + boundsMax.x) * 0.5f;
                y = boundsMax.y - boundsMin.y > halfH * 2f ? Mathf.Clamp(y, boundsMin.y + halfH, boundsMax.y - halfH) : (boundsMin.y + boundsMax.y) * 0.5f;
            }
            return new Vector3(x, y, -10f);
        }
    }
}
