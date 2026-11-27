using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Wickfall.Menu
{
    /// <summary>
    /// Logic of the Wickfall main menu: Play / Continue / Options / Exit.
    /// Works with mouse, keyboard (arrows + Enter, Esc closes Options) and gamepad,
    /// because it only relies on the UI EventSystem (no Input.* calls).
    /// All references are filled in automatically by Wickfall > Build Main Menu Scene.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        // Set this key to 1 from your game (e.g. at the brazier checkpoint) to enable "Continue".
        public const string SaveKey = "wickfall.hasSave";
        public const string VolumeKey = "wickfall.volume";
        public const string ContinueKey = "wickfall.continue";   // Part 2+: 1 = start Game from the last brazier

        [Header("Scene to load when pressing Play")]
        public string gameSceneName = "Game";

        [Header("Main panel")]
        public GameObject mainPanel;
        public Button playButton;
        public Button continueButton;
        public Button optionsButton;
        public Button exitButton;
        public RectTransform candleCursor;
        public float cursorSpeed = 16f;

        [Header("Options panel")]
        public GameObject optionsPanel;
        public Slider volumeSlider;
        public Button backButton;

        [Header("Fade")]
        public Image fade;
        public float fadeTime = 0.6f;

        GameObject lastSelected;
        bool loading;

        void Awake()
        {
            if (playButton) playButton.onClick.AddListener(Play);
            if (continueButton) continueButton.onClick.AddListener(Continue);
            if (optionsButton) optionsButton.onClick.AddListener(OpenOptions);
            if (exitButton) exitButton.onClick.AddListener(Exit);
            if (backButton) backButton.onClick.AddListener(CloseOptions);
            if (volumeSlider) volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        void Start()
        {
            float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            AudioListener.volume = volume;
            if (volumeSlider) volumeSlider.SetValueWithoutNotify(volume);

            if (continueButton) continueButton.interactable = PlayerPrefs.GetInt(SaveKey, 0) == 1;

            if (optionsPanel) optionsPanel.SetActive(false);
            if (mainPanel) mainPanel.SetActive(true);
            Select(playButton);

            if (fade)
            {
                SetFade(1f);
                StartCoroutine(Fade(1f, 0f));
            }
        }

        void Update()
        {
            EventSystem es = EventSystem.current;
            if (es == null) return;

            // If the player clicks on empty space the selection is lost: restore it so the keyboard keeps working.
            GameObject current = es.currentSelectedGameObject;
            if (current == null && lastSelected != null && lastSelected.activeInHierarchy)
            {
                es.SetSelectedGameObject(lastSelected);
                current = lastSelected;
            }
            if (current != null) lastSelected = current;

            // The little candle follows the selected button.
            if (candleCursor != null && mainPanel != null && mainPanel.activeInHierarchy && current != null)
            {
                RectTransform rt = current.transform as RectTransform;
                if (rt != null && rt.parent == candleCursor.parent)
                {
                    float target = rt.anchoredPosition.y - rt.rect.height + 4f;
                    Vector2 p = candleCursor.anchoredPosition;
                    p.y = Mathf.Lerp(p.y, target, 1f - Mathf.Exp(-cursorSpeed * Time.unscaledDeltaTime));
                    candleCursor.anchoredPosition = p;
                }
            }
        }

        // ---------------------------------------------------------------- buttons
        public void Play()
        {
            if (loading) return;
            PlayerPrefs.SetInt(ContinueKey, 0);   // new game
            StartLoading();
        }

        public void Continue()
        {
            if (loading) return;
            PlayerPrefs.SetInt(ContinueKey, 1);   // resume from the last brazier
            StartLoading();
        }

        void StartLoading()
        {
            loading = true;
            StartCoroutine(LoadRoutine());
        }

        public void OpenOptions()
        {
            if (mainPanel) mainPanel.SetActive(false);
            if (optionsPanel) optionsPanel.SetActive(true);
            Select(backButton);
        }

        public void CloseOptions()
        {
            PlayerPrefs.Save();
            if (optionsPanel) optionsPanel.SetActive(false);
            if (mainPanel) mainPanel.SetActive(true);
            Select(optionsButton);
        }

        public void SetVolume(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumeKey, value);
        }

        public void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------------------------------------------------------------- helpers
        void Select(Selectable s)
        {
            if (s != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        IEnumerator LoadRoutine()
        {
            if (fade)
            {
                fade.raycastTarget = true; // block clicks while fading out
                yield return Fade(0f, 1f);
            }
            SceneManager.LoadScene(gameSceneName);
        }

        IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            while (t < fadeTime)
            {
                t += Time.unscaledDeltaTime;
                SetFade(Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeTime)));
                yield return null;
            }
            SetFade(to);
        }

        void SetFade(float a)
        {
            Color c = fade.color;
            c.a = a;
            fade.color = c;
        }
    }
}
