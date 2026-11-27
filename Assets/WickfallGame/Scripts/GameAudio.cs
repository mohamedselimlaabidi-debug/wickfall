using UnityEngine;

namespace Wickfall.Gameplay
{
    public enum Sfx { Swing, Hit, Hurt, Pickup, Brazier, EnemyDie, Victory, GameOver }

    /// <summary>Plays the small sound effects. Null-safe: a missing clip is simply silent.</summary>
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        public AudioClip swing, hit, hurt, pickup, brazier, enemyDie, victory, gameOver;
        public float volume = 0.7f;

        AudioSource source;

        void Awake()
        {
            Instance = this;
            source = gameObject.GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Play(Sfx sfx)
        {
            if (Instance == null) return;
            AudioClip c = null;
            switch (sfx)
            {
                case Sfx.Swing: c = Instance.swing; break;
                case Sfx.Hit: c = Instance.hit; break;
                case Sfx.Hurt: c = Instance.hurt; break;
                case Sfx.Pickup: c = Instance.pickup; break;
                case Sfx.Brazier: c = Instance.brazier; break;
                case Sfx.EnemyDie: c = Instance.enemyDie; break;
                case Sfx.Victory: c = Instance.victory; break;
                case Sfx.GameOver: c = Instance.gameOver; break;
            }
            if (c != null) Instance.source.PlayOneShot(c, Instance.volume);
        }
    }
}
