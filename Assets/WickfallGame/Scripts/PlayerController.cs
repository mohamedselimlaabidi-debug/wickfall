using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>Top-down movement (WASD / arrows), sprint (Shift), sprite animation, knockback and hurt flash.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerWax))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 3.6f;
        public float sprintMultiplier = 1.6f;
        public float sprintWaxPerSecond = 2.5f;

        [Header("Animation (assigned by the scene builder)")]
        public Sprite[] downFrames;
        public Sprite[] upFrames;
        public Sprite attackFrame;
        public float walkFps = 9f;

        Rigidbody2D rb;
        SpriteRenderer sr;
        PlayerWax wax;

        Vector2 input;
        Vector2 knock;
        float animTime;
        float attackPoseTimer;
        float hurtTimer;
        bool facingUp;

        public Vector2 Facing { get; private set; }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            sr = GetComponent<SpriteRenderer>();
            wax = GetComponent<PlayerWax>();
            Facing = Vector2.down;
            wax.Damaged += OnDamaged;
        }

        void OnDestroy() { if (wax != null) wax.Damaged -= OnDamaged; }

        void OnDamaged() { hurtTimer = 0.25f; }

        public void Knockback(Vector2 velocity) { knock = velocity; }

        public void AttackPose(float seconds) { attackPoseTimer = seconds; }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            bool canAct = !wax.Dead && (gm == null || gm.IsPlaying);

            input = canAct ? GameInput.Move : Vector2.zero;
            if (input.sqrMagnitude > 0.01f) Facing = input.normalized;

            if (canAct && input.sqrMagnitude > 0.01f && GameInput.Sprint && wax.Wax > 5f)
                wax.Burn(sprintWaxPerSecond * Time.deltaTime);

            Animate();
        }

        void FixedUpdate()
        {
            bool sprinting = input.sqrMagnitude > 0.01f && GameInput.Sprint && wax.Wax > 5f && !wax.Dead;
            float speed = walkSpeed * (sprinting ? sprintMultiplier : 1f);
            rb.linearVelocity = input * speed + knock;
            knock = Vector2.Lerp(knock, Vector2.zero, 1f - Mathf.Exp(-12f * Time.fixedDeltaTime));
        }

        void Animate()
        {
            if (sr == null) return;
            bool moving = input.sqrMagnitude > 0.01f;

            if (moving)
            {
                animTime += Time.deltaTime * walkFps * (GameInput.Sprint ? 1.4f : 1f);
                facingUp = input.y > 0.4f && Mathf.Abs(input.y) >= Mathf.Abs(input.x) * 0.8f;
                if (Mathf.Abs(input.x) > 0.1f) sr.flipX = input.x < 0f;
            }

            if (attackPoseTimer > 0f)
            {
                attackPoseTimer -= Time.deltaTime;
                if (attackFrame != null) sr.sprite = attackFrame;
                sr.flipX = Facing.x < 0f;
            }
            else
            {
                Sprite[] set = facingUp ? upFrames : downFrames;
                if (set != null && set.Length > 0)
                {
                    int idx = moving ? Mathf.FloorToInt(animTime) % set.Length : 0;
                    sr.sprite = set[idx];
                }
            }

            if (wax.Dead) sr.color = Color.Lerp(sr.color, new Color(0.3f, 0.3f, 0.3f, 0.6f), Time.deltaTime * 3f);
            else if (hurtTimer > 0f)
            {
                hurtTimer -= Time.deltaTime;
                sr.color = new Color(1f, 0.35f, 0.3f);
            }
            else sr.color = Color.white;
        }
    }
}
