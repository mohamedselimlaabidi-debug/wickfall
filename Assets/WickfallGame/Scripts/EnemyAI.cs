using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>Simple enemy: wanders near home, detects the player (radius + line of sight), chases, winds up and attacks.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyAI : MonoBehaviour
    {
        public float wanderSpeed = 0.7f;
        public float chaseSpeed = 2.1f;
        public float detectRadius = 6f;
        public float loseRadius = 10f;
        public float attackRange = 0.9f;
        public float attackDamage = 8f;
        public float attackCooldown = 1.2f;
        public float windup = 0.35f;
        public float leashRadius = 3f;

        public Sprite[] walkFrames;
        public float walkFps = 7f;

        enum State { Idle, Chase, Windup }

        Rigidbody2D rb;
        SpriteRenderer sr;
        PlayerWax player;
        State state = State.Idle;

        Vector2 home;
        Vector2 wanderDir;
        float wanderTimer;
        Vector2 knock;
        float nextAttack;
        float windupTimer;
        float sightTimer;
        bool sees;
        float stuckTimer;
        float sideStepTimer;
        Vector2 sideStepDir;
        float animTime;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            sr = GetComponent<SpriteRenderer>();
        }

        void Start()
        {
            home = transform.position;
            player = FindFirstObjectByType<PlayerWax>();
            animTime = Random.value * 10f;
        }

        public void Knockback(Vector2 v) { knock = v; }
        public void Alert() { if (state == State.Idle) state = State.Chase; }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (player == null || player.Dead || (gm != null && !gm.IsPlaying)) { sees = false; }
            else
            {
                sightTimer -= Time.deltaTime;
                if (sightTimer <= 0f) { sightTimer = 0.2f; sees = CanSeePlayer(); }
            }

            Vector2 pos = transform.position;
            float dist = (player != null) ? Vector2.Distance(pos, player.transform.position) : 999f;

            switch (state)
            {
                case State.Idle:
                    if (sees && dist <= detectRadius) state = State.Chase;
                    break;
                case State.Chase:
                    if (player == null || player.Dead || dist > loseRadius) state = State.Idle;
                    else if (dist <= attackRange && Time.time >= nextAttack) { state = State.Windup; windupTimer = windup; }
                    break;
                case State.Windup:
                    windupTimer -= Time.deltaTime;
                    if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.2f), 1f - Mathf.Clamp01(windupTimer / windup));
                    if (windupTimer <= 0f)
                    {
                        if (player != null && !player.Dead && Vector2.Distance(pos, player.transform.position) <= attackRange * 1.4f)
                            player.TakeDamage(attackDamage, pos);
                        nextAttack = Time.time + attackCooldown;
                        state = State.Chase;
                    }
                    break;
            }
            Animate();
        }

        void FixedUpdate()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) { rb.linearVelocity = Vector2.zero; return; }

            Vector2 vel = Vector2.zero;
            Vector2 pos = rb.position;

            if (state == State.Chase && player != null)
            {
                Vector2 dir = ((Vector2)player.transform.position - pos).normalized;
                if (sideStepTimer > 0f) { sideStepTimer -= Time.fixedDeltaTime; dir = sideStepDir; }
                else
                {
                    // blocked by a wall/obstacle? try a sidestep
                    if (rb.linearVelocity.magnitude < chaseSpeed * 0.25f) stuckTimer += Time.fixedDeltaTime; else stuckTimer = 0f;
                    if (stuckTimer > 0.35f)
                    {
                        stuckTimer = 0f;
                        sideStepTimer = 0.6f;
                        Vector2 perp = new Vector2(-dir.y, dir.x);
                        sideStepDir = (Random.value < 0.5f ? perp : -perp).normalized;
                    }
                }
                vel = dir * chaseSpeed;
                if (sr != null && Mathf.Abs(dir.x) > 0.1f) sr.flipX = dir.x < 0f;
            }
            else if (state == State.Idle)
            {
                wanderTimer -= Time.fixedDeltaTime;
                if (wanderTimer <= 0f)
                {
                    wanderTimer = Random.Range(1.2f, 3f);
                    Vector2 toHome = home - pos;
                    if (toHome.magnitude > leashRadius) wanderDir = toHome.normalized;
                    else wanderDir = Random.value < 0.35f ? Vector2.zero : Random.insideUnitCircle.normalized;
                }
                vel = wanderDir * wanderSpeed;
                if (sr != null && Mathf.Abs(wanderDir.x) > 0.1f) sr.flipX = wanderDir.x < 0f;
            }

            rb.linearVelocity = vel + knock;
            knock = Vector2.Lerp(knock, Vector2.zero, 1f - Mathf.Exp(-10f * Time.fixedDeltaTime));
        }

        bool CanSeePlayer()
        {
            Vector2 from = (Vector2)transform.position + Vector2.up * 0.4f;
            Vector2 to = (Vector2)player.transform.position + Vector2.up * 0.4f;
            Vector2 d = to - from;
            float len = d.magnitude;
            if (len > detectRadius * 1.5f) return false;
            RaycastHit2D[] hits = Physics2D.RaycastAll(from, d / Mathf.Max(len, 0.0001f), len);
            float best = float.MaxValue;
            bool playerFirst = true;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<EnemyAI>() != null) continue;      // other enemies do not block sight
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    playerFirst = c.GetComponentInParent<PlayerWax>() != null;
                }
            }
            return playerFirst;
        }

        void Animate()
        {
            if (sr == null || walkFrames == null || walkFrames.Length == 0) return;
            bool moving = rb.linearVelocity.sqrMagnitude > 0.05f;
            if (moving) animTime += Time.deltaTime * walkFps * (state == State.Chase ? 1.5f : 1f);
            sr.sprite = walkFrames[moving ? Mathf.FloorToInt(animTime) % walkFrames.Length : 0];
        }
    }
}
