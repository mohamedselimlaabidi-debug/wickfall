using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>A wax shard: floats, is attracted when the player is near, restores wax on contact.</summary>
    public class WaxPickup : MonoBehaviour
    {
        public float amount = 20f;
        public float magnetRadius = 1.8f;
        public float magnetSpeed = 5f;

        PlayerWax player;
        Vector3 basePos;
        float phase;
        bool taken;

        void Start()
        {
            player = FindFirstObjectByType<PlayerWax>();
            basePos = transform.position;
            phase = Random.value * 6.28f;
        }

        void Update()
        {
            if (taken) return;
            if (player != null && !player.Dead)
            {
                Vector3 to = player.transform.position + Vector3.up * 0.4f - transform.position;
                if (to.magnitude < magnetRadius)
                {
                    transform.position += to.normalized * magnetSpeed * Time.deltaTime;
                    basePos = transform.position;
                    return;
                }
            }
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f + phase) * 0.06f;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken) return;
            PlayerWax w = other.GetComponentInParent<PlayerWax>();
            if (w == null || w.Dead) return;
            taken = true;
            w.Restore(amount);
            GameAudio.Play(Sfx.Pickup);
            Destroy(gameObject);
        }
    }
}
