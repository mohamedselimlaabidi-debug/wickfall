using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>
    /// Darkens the whole screen except around FlameLights. A small texture (one pixel = a patch of the screen)
    /// is rewritten every frame and stretched over the camera view with bilinear filtering = soft light edges.
    /// Pure SpriteRenderer + Texture2D: no shader, no URP/2D Lights required.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class DarknessOverlay : MonoBehaviour
    {
        [Range(0f, 1f)] public float ambientDarkness = 0.93f;
        public Color darkColor = new Color(0.02f, 0.015f, 0.04f);
        public int width = 128, height = 72;
        public Material material;          // unlit sprite material (assigned by the scene builder)
        public int sortingOrder = 100;

        Texture2D tex;
        Color32[] pixels;
        SpriteRenderer sr;
        Camera cam;

        void Awake()
        {
            tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            pixels = new Color32[width * height];

            Sprite s = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width);
            sr = gameObject.GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = sortingOrder;
            if (material != null) sr.sharedMaterial = material;
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || !cam.orthographic) return;

            float viewH = cam.orthographicSize * 2f;
            float viewW = viewH * cam.aspect;
            Vector3 c = cam.transform.position;
            transform.position = new Vector3(c.x, c.y, 0f);
            transform.localScale = new Vector3(viewW * 1.02f, viewH * 1.02f * ((float)width / height), 1f);

            float x0 = c.x - viewW * 0.5f, y0 = c.y - viewH * 0.5f;
            float stepX = viewW / width, stepY = viewH / height;

            var lights = FlameLight.All;
            Color32 dark = (Color32)darkColor;

            for (int j = 0; j < height; j++)
            {
                float wy = y0 + (j + 0.5f) * stepY;
                for (int i = 0; i < width; i++)
                {
                    float wx = x0 + (i + 0.5f) * stepX;
                    float unlit = 1f;                                  // product of (1 - light_k)
                    for (int k = 0; k < lights.Count; k++)
                    {
                        FlameLight l = lights[k];
                        float r = l.CurrentRadius;
                        if (r <= 0.01f) continue;
                        Vector2 p = l.Position;
                        float dx = wx - p.x, dy = wy - p.y;
                        float d2 = dx * dx + dy * dy;
                        if (d2 >= r * r) continue;
                        float t = 1f - Mathf.Sqrt(d2) / r;
                        t = t * t * (3f - 2f * t) * l.intensity;       // smoothstep falloff
                        unlit *= (1f - Mathf.Clamp01(t));
                    }
                    dark.a = (byte)Mathf.Clamp(Mathf.RoundToInt(ambientDarkness * unlit * 255f), 0, 255);
                    pixels[j * width + i] = dark;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        void OnDestroy() { if (tex != null) Destroy(tex); }
    }
}
