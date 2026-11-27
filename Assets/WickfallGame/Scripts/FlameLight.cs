using System.Collections.Generic;
using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>
    /// A light source for the DarknessOverlay (works in any render pipeline, no URP needed).
    /// Torches, braziers and the player's flame all use it.
    /// </summary>
    public class FlameLight : MonoBehaviour
    {
        public static readonly List<FlameLight> All = new List<FlameLight>();

        public float radius = 4f;
        [Range(0f, 1.5f)] public float intensity = 1f;
        [Range(0f, 0.4f)] public float flicker = 0.08f;
        public float flickerSpeed = 3f;
        public Vector2 offset = Vector2.zero;

        float seed;

        public float CurrentRadius { get; private set; }
        public Vector2 Position { get { return (Vector2)transform.position + offset; } }

        void OnEnable() { All.Add(this); seed = Random.value * 100f; CurrentRadius = radius; }
        void OnDisable() { All.Remove(this); }

        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * flickerSpeed, seed);
            CurrentRadius = Mathf.Max(0f, radius * (1f + (n - 0.5f) * 2f * flicker));
        }
    }
}
