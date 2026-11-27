using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wickfall.Menu;

namespace Wickfall.Gameplay
{
    public enum GameState { Playing, Paused, Dying, GameOver, Victory }

    /// <summary>Game flow: states, pause, game over, victory, checkpoint save/load, scene changes.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public string mainMenuSceneName = "MainMenu";

        const string CpXKey = "wickfall.cp.x";
        const string CpYKey = "wickfall.cp.y";
        const string CpIdKey = "wickfall.cp.id";

        public GameState State { get; private set; }
        public bool IsPlaying { get { return State == GameState.Playing; } }

        public int EnemiesTotal { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public int BraziersTotal { get; private set; }
        public int BraziersLit { get; private set; }
        public bool HasCheckpoint { get { return PlayerPrefs.GetInt(MainMenuController.SaveKey, 0) == 1 && PlayerPrefs.HasKey(CpIdKey); } }

        public PlayerWax Player { get; private set; }

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            State = GameState.Playing;
            AudioListener.volume = PlayerPrefs.GetFloat(MainMenuController.VolumeKey, 1f);
        }

        void Start()
        {
            Player = FindFirstObjectByType<PlayerWax>();
            EnemiesTotal = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).Length;
            Brazier[] braziers = FindObjectsByType<Brazier>(FindObjectsSortMode.None);
            BraziersTotal = braziers.Length;

            if (Player != null) Player.Died += OnPlayerDied;

            // "Continue" from the main menu -> start at the last lit brazier
            if (PlayerPrefs.GetInt(MainMenuController.ContinueKey, 0) == 1 && HasCheckpoint && Player != null)
            {
                string id = PlayerPrefs.GetString(CpIdKey, "");
                Vector2 p = new Vector2(PlayerPrefs.GetFloat(CpXKey), PlayerPrefs.GetFloat(CpYKey));
                Rigidbody2D rb = Player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.position = p;
                Player.transform.position = p;
                foreach (Brazier b in braziers)
                    if (b.id == id) { b.SetActivatedSilently(); BraziersLit++; }
                CameraFollow cf = FindFirstObjectByType<CameraFollow>();
                if (cf != null) cf.Snap();
            }
        }

        void OnDestroy()
        {
            if (Player != null) Player.Died -= OnPlayerDied;
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (GameInput.PausePressed)
            {
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
            }
        }

        // ------------------------------------------------------------ events from gameplay
        public void EnemyKilled() { EnemiesDefeated++; }

        public void BrazierActivated(Brazier b)
        {
            BraziersLit++;
            if (b.isGoal)
            {
                StartCoroutine(VictoryRoutine());
                return;
            }
            // checkpoint: save position + remember that a save exists (enables "Continue")
            Vector3 p = b.transform.position + Vector3.down * 0.9f;
            PlayerPrefs.SetFloat(CpXKey, p.x);
            PlayerPrefs.SetFloat(CpYKey, p.y);
            PlayerPrefs.SetString(CpIdKey, b.id);
            PlayerPrefs.SetInt(MainMenuController.SaveKey, 1);
            PlayerPrefs.Save();
        }

        void OnPlayerDied()
        {
            if (State != GameState.Playing) return;
            State = GameState.Dying;
            GameAudio.Play(Sfx.GameOver);
            StartCoroutine(GameOverRoutine());
        }

        IEnumerator GameOverRoutine()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            State = GameState.GameOver;
            Time.timeScale = 0f;
        }

        IEnumerator VictoryRoutine()
        {
            GameAudio.Play(Sfx.Victory);
            yield return new WaitForSecondsRealtime(1.5f);
            if (State == GameState.Playing)
            {
                State = GameState.Victory;
                Time.timeScale = 0f;
            }
        }

        // ------------------------------------------------------------ buttons
        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            Time.timeScale = 1f;
        }

        /// <summary>Restart the level from the beginning.</summary>
        public void Restart()
        {
            PlayerPrefs.SetInt(MainMenuController.ContinueKey, 0);
            Reload();
        }

        /// <summary>Restart the level from the last lit brazier.</summary>
        public void RetryFromCheckpoint()
        {
            PlayerPrefs.SetInt(MainMenuController.ContinueKey, HasCheckpoint ? 1 : 0);
            Reload();
        }

        public void ToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        void Reload()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
