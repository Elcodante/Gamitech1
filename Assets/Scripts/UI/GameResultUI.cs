using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gamitech.UI
{
    /// <summary>
    /// Controls the uGUI Win and Lose panels on a gameplay Canvas with pop-in scale animation.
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
        private Transform _animatingCard;
        private Coroutine _slowMoCoroutine;
        private float _popTimer;
        private const float PopDuration = 0.20f;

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
            if (_slowMoCoroutine != null)
            {
                StopCoroutine(_slowMoCoroutine);
                _slowMoCoroutine = null;
                if (!PauseMenuUI.IsGamePaused)
                {
                    Time.timeScale = 1f;
                }
            }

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

        private void Update()
        {
            if (_popTimer <= 0f || _animatingCard == null)
            {
                return;
            }

            _popTimer = Mathf.Max(0f, _popTimer - Time.unscaledDeltaTime);
            float t = 1f - (_popTimer / PopDuration);
            float s = Mathf.Lerp(0.82f, 1.0f, t);
            _animatingCard.localScale = new Vector3(s, s, 1f);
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
                StartCardPop(winPanel.transform.Find("WinCard"));
            }

            FreezePlayer();
            if (gameObject.activeInHierarchy)
            {
                if (_slowMoCoroutine != null) StopCoroutine(_slowMoCoroutine);
                _slowMoCoroutine = StartCoroutine(VictorySlowMoRoutine());
            }
        }

        private IEnumerator VictorySlowMoRoutine()
        {
            Time.timeScale = 0.35f;
            yield return new WaitForSecondsRealtime(0.20f);
            if (!PauseMenuUI.IsGamePaused)
            {
                Time.timeScale = 1f;
            }
            _slowMoCoroutine = null;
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
                StartCardPop(losePanel.transform.Find("LoseCard"));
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

        private void StartCardPop(Transform card)
        {
            _animatingCard = card;
            if (_animatingCard != null)
            {
                _animatingCard.localScale = new Vector3(0.82f, 0.82f, 1f);
                _popTimer = PopDuration;
            }
        }

        private void OnNextClicked()
        {
            Time.timeScale = 1f;
            string targetScene = !string.IsNullOrEmpty(_nextSceneName) ? _nextSceneName : mainMenuSceneName;
            if (!string.IsNullOrEmpty(targetScene))
            {
                SceneTransition.LoadScene(targetScene);
            }
        }

        private void OnMainMenuClicked()
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                SceneTransition.LoadScene(mainMenuSceneName);
            }
        }

        private void OnRestartClicked()
        {
            Time.timeScale = 1f;
            SceneTransition.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
