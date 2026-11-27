using UnityEngine;
using UnityEngine.UI;

namespace Wickfall.Menu
{
    /// <summary>
    /// Makes flames feel alive: swaps between a few flame frames at random intervals
    /// and pulses the soft glow behind them. Works on UI Image and on SpriteRenderer.
    /// Leave "frames" empty to only pulse the glow.
    /// </summary>
    public class SpriteFlicker : MonoBehaviour
    {
        public Sprite[] frames;
        public Vector2 intervalRange = new Vector2(0.08f, 0.18f);
        [Tooltip("UI only: size = sprite pixels * pixelScale (keeps frames of different size undistorted).")]
        public float pixelScale = 1f;

        [Header("Glow pulse (optional)")]
        public Image glow;
        public float glowBaseAlpha = 0.5f;
        [Range(0f, 1f)] public float glowVariation = 0.35f;
        public float glowNoiseSpeed = 2.5f;

        Image image;
        SpriteRenderer spriteRenderer;
        RectTransform rect;
        float timer;
        int index;
        float seed;

        void Awake()
        {
            image = GetComponent<Image>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            rect = transform as RectTransform;
            seed = Random.value * 100f;
            timer = Random.Range(intervalRange.x, intervalRange.y);
        }

        void Update()
        {
            if (frames != null && frames.Length > 1)
            {
                timer -= Time.unscaledDeltaTime;
                if (timer <= 0f)
                {
                    int next = index;
                    while (next == index) next = Random.Range(0, frames.Length);
                    index = next;
                    Apply(frames[index]);
                    timer = Random.Range(intervalRange.x, intervalRange.y);
                }
            }

            if (glow != null)
            {
                float n = Mathf.PerlinNoise(Time.unscaledTime * glowNoiseSpeed, seed);
                Color c = glow.color;
                c.a = Mathf.Clamp01(glowBaseAlpha * (1f + (n - 0.5f) * 2f * glowVariation));
                glow.color = c;
            }
        }

        void Apply(Sprite s)
        {
            if (s == null) return;
            if (image != null)
            {
                image.sprite = s;
                if (rect != null) rect.sizeDelta = s.rect.size * pixelScale;
            }
            if (spriteRenderer != null) spriteRenderer.sprite = s;
        }
    }
}
