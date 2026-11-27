using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>Links the player's FlameLight radius to the remaining wax (less wax = smaller light).</summary>
    [RequireComponent(typeof(FlameLight))]
    [RequireComponent(typeof(PlayerWax))]
    public class PlayerLight : MonoBehaviour
    {
        public float minRadius = 1.6f;
        public float maxRadius = 7.5f;
        public float smoothing = 6f;

        FlameLight flame;
        PlayerWax wax;

        void Awake()
        {
            flame = GetComponent<FlameLight>();
            wax = GetComponent<PlayerWax>();
            flame.radius = maxRadius;
        }

        void Update()
        {
            float target = wax.Dead ? 0f : Mathf.Lerp(minRadius, maxRadius, Mathf.Clamp01(wax.Fraction));
            flame.radius = Mathf.Lerp(flame.radius, target, 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            // flicker gets stronger when the flame is low
            flame.flicker = Mathf.Lerp(0.18f, 0.06f, Mathf.Clamp01(wax.Fraction));
        }
    }
}
