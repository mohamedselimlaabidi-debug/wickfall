using System.Collections;
using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>Enemy life, hit reaction, death and wax drop.</summary>
    public class EnemyHealth : MonoBehaviour
    {
        public float maxHealth = 40f;
        public Sprite deathSprite;
        public GameObject dropPrefab;
        [Range(0f, 1f)] public float dropChance = 0.6f;

        public float Health { get; private set; }
        public bool Dead { get; private set; }

        SpriteRenderer sr;
        float flash;

        void Awake()
        {
            Health = maxHealth;
            sr = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (Dead || sr == null) return;
            if (flash > 0f) { flash -= Time.deltaTime; sr.color = new Color(1f, 0.6f, 0.5f); }
            else sr.color = Color.white;
        }

        public bool TakeDamage(float damage, Vector2 direction)
        {
            if (Dead) return false;
            Health -= damage;
            flash = 0.12f;
            EnemyAI ai = GetComponent<EnemyAI>();
            if (ai != null) { ai.Knockback(direction.normalized * 7f); ai.Alert(); }
            if (Health <= 0f) Die();
            return true;
        }

        void Die()
        {
            Dead = true;
            GameAudio.Play(Sfx.EnemyDie);

            EnemyAI ai = GetComponent<EnemyAI>();
            if (ai != null) ai.enabled = false;
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null) { rb.linearVelocity = Vector2.zero; rb.simulated = false; }
            foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = false;

            if (dropPrefab != null && Random.value <= dropChance)
                Instantiate(dropPrefab, transform.position + Vector3.up * 0.2f, Quaternion.identity);

            if (GameManager.Instance != null) GameManager.Instance.EnemyKilled();
            StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            if (sr != null && deathSprite != null) sr.sprite = deathSprite;
            float t = 0f;
            const float duration = 0.8f;
            while (t < duration)
            {
                t += Time.deltaTime;
                if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - t / duration);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
