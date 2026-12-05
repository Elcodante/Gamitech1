using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gamitech.UI
{
    /// <summary>
    /// Controls the uGUI Win and Lose panels on a gameplay Canvas.
    /// Win displays Next and Main Menu buttons; Lose displays Restart button.
    /// </summary>
    public class GameResultUI : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string defaultNextSceneName = "Level_01";

        [Header("Panels")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button nextButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;
        [SerializeField] private UnityEngine.UI.Button restartButton;

        [Header("References")]
        [SerializeField] private PlayerDeath playerDeath;
        [SerializeField] private ExitDoor exitDoor;

        private string _nextSceneName;

        private void Awake()
        {
            _nextSceneName = defaultNextSceneName;
            HideAllPanels();
        }

        private void OnEnable()
        {
            if (playerDeath == null)
            {
                playerDeath = FindAnyObjectByType<PlayerDeath>();
            }

            if (exitDoor == null)
            {
                exitDoor = FindAnyObjectByType<ExitDoor>();
            }

            if (playerDeath != null)
            {
                playerDeath.OutOfLives += ShowLose;
            }

            if (exitDoor != null)
            {
                exitDoor.LevelCompleted += ShowWin;
                if (!string.IsNullOrEmpty(exitDoor.NextSceneName))
                {
                    _nextSceneName = exitDoor.NextSceneName;
                }
            }

            if (nextButton != null)
            {
                nextButton.onClick.AddListener(OnNextClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartClicked);
            }
        }

        private void OnDisable()
        {
            if (playerDeath != null)
            {
                playerDeath.OutOfLives -= ShowLose;
            }

            if (exitDoor != null)
            {
                exitDoor.LevelCompleted -= ShowWin;
            }

            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(OnNextClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartClicked);
            }
        }

        /// <summary>
        /// Displays the Win panel with Next and Main Menu buttons.
        /// </summary>
        public void ShowWin(string nextSceneName)
        {
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                _nextSceneName = nextSceneName;
            }

            if (losePanel != null)
            {
                losePanel.SetActive(false);
            }

            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            FreezePlayer();
        }

        /// <summary>
        /// Displays the Lose panel with the Restart button.
        /// </summary>
        public void ShowLose()
        {
            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            if (losePanel != null)
            {
                losePanel.SetActive(true);
            }

            FreezePlayer();
        }

        /// <summary>
        /// Hides both Win and Lose panels.
        /// </summary>
        public void HideAllPanels()
        {
            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            if (losePanel != null)
            {
                losePanel.SetActive(false);
            }
        }

        private void OnNextClicked()
        {
            string targetScene = !string.IsNullOrEmpty(_nextSceneName) ? _nextSceneName : mainMenuSceneName;
            if (!string.IsNullOrEmpty(targetScene))
            {
                SceneManager.LoadScene(targetScene);
            }
        }

        private void OnMainMenuClicked()
        {
            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
        }

        private void OnRestartClicked()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void FreezePlayer()
        {
            playerMovement pm = FindAnyObjectByType<playerMovement>();
            if (pm != null)
            {
                pm.SetControlsEnabled(false);
                pm.ResetMovementState();
            }

            if (pm != null && pm.TryGetComponent<Rigidbody2D>(out var rb))
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }
        }
    }
}

