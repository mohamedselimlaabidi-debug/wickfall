using System;
using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>The player's wax = life + light. Burns slowly, is lost on damage, restored by shards and braziers.</summary>
    public class PlayerWax : MonoBehaviour
    {
        public float maxWax = 100f;
        public float passiveDrain = 0.6f;          // wax per second just for burning
        public float invulnerableTime = 0.7f;

        public float Wax { get; private set; }
        public float Fraction { get { return maxWax <= 0f ? 0f : Wax / maxWax; } }
        public bool Dead { get; private set; }

        public event Action Damaged;
        public event Action Died;

        float invuln;

        void Awake() { Wax = maxWax; }

        void Update()
        {
            if (Dead) return;
            if (invuln > 0f) invuln -= Time.deltaTime;
            GameManager gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            Burn(passiveDrain * Time.deltaTime);
        }

        public void Burn(float amount)
        {
            if (Dead || amount <= 0f) return;
            Wax = Mathf.Max(0f, Wax - amount);
            if (Wax <= 0f) Die();
        }

        /// <summary>Returns true if the hit landed (false while invulnerable or dead).</summary>
        public bool TakeDamage(float damage, Vector2 sourcePosition)
        {
            if (Dead || invuln > 0f) return false;
            invuln = invulnerableTime;
            Wax = Mathf.Max(0f, Wax - damage);
            GameAudio.Play(Sfx.Hurt);

            PlayerController pc = GetComponent<PlayerController>();
            if (pc != null)
            {
                Vector2 away = (Vector2)transform.position - sourcePosition;
                if (away.sqrMagnitude < 0.0001f) away = Vector2.down;
                pc.Knockback(away.normalized * 6f);
            }
            if (Damaged != null) Damaged();
            if (Wax <= 0f) Die();
            return true;
        }

        public void Restore(float amount)
        {
            if (Dead) return;
            Wax = Mathf.Min(maxWax, Wax + amount);
        }

        public void SetWax(float value)
        {
            Wax = Mathf.Clamp(value, 0f, maxWax);
        }

        void Die()
        {
            if (Dead) return;
            Dead = true;
            if (Died != null) Died();
        }
    }
}
