using UnityEngine;

namespace Wickfall.Gameplay
{
    /// <summary>
    /// Checkpoint / goal. Touching it lights it (first time), saves the checkpoint and refills wax.
    /// While the player stands near a lit brazier, wax regenerates. The goal brazier ends the level.
    /// </summary>
    public class Brazier : MonoBehaviour
    {
        public string id = "checkpoint";
        public bool isGoal = false;
        public Sprite litSprite;
        public Sprite unlitSprite;
        public float healPerSecond = 12f;

        public FlameLight flame;
        public Transform glow;

        public bool Activated { get; private set; }

        SpriteRenderer sr;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (flame == null) flame = GetComponentInChildren<FlameLight>();
            Apply();
        }

        void Apply()
        {
            if (sr != null) sr.sprite = Activated ? litSprite : unlitSprite;
            if (flame != null) { flame.radius = Activated ? 6f : 1.4f; flame.intensity = Activated ? 1f : 0.5f; }
            if (glow != null) glow.gameObject.SetActive(Activated);
        }

        /// <summary>Used when loading a saved game: shows the brazier lit without triggering anything.</summary>
        public void SetActivatedSilently()
        {
            Activated = true;
            Apply();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (Activated) return;
            PlayerWax w = other.GetComponentInParent<PlayerWax>();
            if (w == null || w.Dead) return;

            Activated = true;
            Apply();
            w.SetWax(w.maxWax);
            GameAudio.Play(Sfx.Brazier);
            if (GameManager.Instance != null) GameManager.Instance.BrazierActivated(this);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!Activated) return;
            PlayerWax w = other.GetComponentInParent<PlayerWax>();
            if (w == null || w.Dead) return;
            GameManager gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            w.Restore(healPerSecond * Time.deltaTime);
        }
    }
}
