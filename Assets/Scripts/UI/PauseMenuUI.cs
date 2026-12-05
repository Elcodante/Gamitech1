using Gamitech.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gamitech.UI
{
    /// <summary>
    /// Controls the in-game top-right Pause button and Pause overlay panel
    /// containing BGM/Main/SFX sliders, Resume, and Back to Main Menu.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Scene Navigation")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("UI References")]
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button backToMainMenuButton;
        [SerializeField] private SettingsAudioUI settingsAudioUI;

        [Header("Shortcut")]
        [SerializeField] private InputAction pauseAction;

        public static bool IsGamePaused { get; private set; }

        private playerMovement _playerMovement;
        private PlayerDeath _playerDeath;
        private ExitDoor _exitDoor;
        private bool _isPausedByThis;

        private void Awake()
        {
            if (pauseAction == null || pauseAction.bindings.Count == 0)
            {
                pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            IsGamePaused = false;
        }

        private void OnEnable()
        {
            _playerMovement = FindAnyObjectByType<playerMovement>();
            _playerDeath = FindAnyObjectByType<PlayerDeath>();
            _exitDoor = FindAnyObjectByType<ExitDoor>();

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(TogglePause);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(ResumeGame);
            }

            if (backToMainMenuButton != null)
            {
                backToMainMenuButton.onClick.AddListener(BackToMainMenu);
            }

            if (pauseAction != null)
            {
                pauseAction.performed += OnPauseKeyPerformed;
                pauseAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (_isPausedByThis)
            {
                Time.timeScale = 1f;
                IsGamePaused = false;
                _isPausedByThis = false;
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(TogglePause);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(ResumeGame);
            }

            if (backToMainMenuButton != null)
            {
                backToMainMenuButton.onClick.RemoveListener(BackToMainMenu);
            }

            if (pauseAction != null)
            {
                pauseAction.performed -= OnPauseKeyPerformed;
                pauseAction.Disable();
            }
        }

        /// <summary>
        /// Toggles between paused and playing states.
        /// </summary>
        public void TogglePause()
        {
            if (_isPausedByThis)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        /// <summary>
        /// Pauses gameplay, freezes Time.timeScale, and shows the Pause panel.
        /// </summary>
        public void PauseGame()
        {
            if (_playerDeath != null && _playerDeath.IsOutOfLives)
            {
                return;
            }

            AudioManager.Instance.PlaySFX("click");

            _isPausedByThis = true;
            IsGamePaused = true;
            Time.timeScale = 0f;

            if (_playerMovement == null)
            {
                _playerMovement = FindAnyObjectByType<playerMovement>();
            }

            if (_playerMovement != null)
            {
                _playerMovement.SetControlsEnabled(false);
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
            }

            if (settingsAudioUI != null)
            {
                settingsAudioUI.SyncSlidersFromAudioManager();
            }
        }

        /// <summary>
        /// Resumes gameplay, restores Time.timeScale, and hides the Pause panel.
        /// </summary>
        public void ResumeGame()
        {
            AudioManager.Instance.PlaySFX("click");

            _isPausedByThis = false;
            IsGamePaused = false;
            Time.timeScale = 1f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            bool gameEnded = (_playerDeath != null && (_playerDeath.IsOutOfLives || _playerDeath.IsDyingOrRespawning)) ||
                             (_exitDoor != null && _exitDoor.IsUnlocked && !gameObject.activeInHierarchy);

            if (_playerMovement != null && !gameEnded)
            {
                _playerMovement.SetControlsEnabled(true);
            }
        }

        /// <summary>
        /// Restores Time.timeScale and returns to the MainMenu scene.
        /// </summary>
        public void BackToMainMenu()
        {
            AudioManager.Instance.PlaySFX("click");

            _isPausedByThis = false;
            IsGamePaused = false;
            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                SceneTransition.LoadScene(mainMenuSceneName);
            }
        }

        private void OnPauseKeyPerformed(InputAction.CallbackContext context)
        {
            TogglePause();
        }
    }
}

