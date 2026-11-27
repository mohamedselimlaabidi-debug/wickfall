using System.Collections.Generic;
using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>Melee attack: Space / J / left click. Hits everything in a circle in front of the player.</summary>
    public class PlayerCombat : MonoBehaviour
    {
        public float damage = 25f;
        public float cooldown = 0.35f;
        public float reach = 0.9f;
        public float hitRadius = 0.8f;
        public float waxCostPerSwing = 1.5f;
        public SpriteRenderer slash;            // child sprite, assigned by the builder

        PlayerController controller;
        PlayerWax wax;
        float nextAttack;
        float slashTimer;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            wax = GetComponent<PlayerWax>();
            if (slash != null) slash.enabled = false;
        }

        void Update()
        {
            if (slashTimer > 0f)
            {
                slashTimer -= Time.deltaTime;
                if (slashTimer <= 0f && slash != null) slash.enabled = false;
            }

            GameManager gm = GameManager.Instance;
            if (wax.Dead || (gm != null && !gm.IsPlaying)) return;
            if (Time.time < nextAttack) return;
            if (GameInput.AttackPressed) Attack();
        }

        void Attack()
        {
            nextAttack = Time.time + cooldown;
            Vector2 dir = controller != null ? controller.Facing : Vector2.down;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
            dir.Normalize();

            wax.Burn(waxCostPerSwing);
            GameAudio.Play(Sfx.Swing);
            if (controller != null) controller.AttackPose(0.18f);

            Vector2 center = (Vector2)transform.position + Vector2.up * 0.5f + dir * reach;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, hitRadius);
            var done = new HashSet<EnemyHealth>();
            bool any = false;
            for (int i = 0; i < hits.Length; i++)
            {
                EnemyHealth e = hits[i].GetComponentInParent<EnemyHealth>();
                if (e == null || done.Contains(e)) continue;
                done.Add(e);
                if (e.TakeDamage(damage, dir)) any = true;
            }
            if (any) GameAudio.Play(Sfx.Hit);

            if (slash != null)
            {
                slash.enabled = true;
                slashTimer = 0.12f;
                slash.transform.position = (Vector3)center;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                slash.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
