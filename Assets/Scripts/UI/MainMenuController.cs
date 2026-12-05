using Gamitech.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gamitech.UI
{
    /// <summary>
    /// Controls the uGUI Main Menu Canvas interactions, scene transition to SampleScene,
    /// and the Settings and Credit modal panels.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Transition")]
        [SerializeField] private string gameplaySceneName = "SampleScene";

        [Header("Main Menu Buttons")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button settingButton;
        [SerializeField] private UnityEngine.UI.Button creditButton;

        [Header("Settings Panel")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private UnityEngine.UI.Button settingsExitButton;

        [Header("Credit Panel")]
        [SerializeField] private GameObject creditPanel;
        [SerializeField] private UnityEngine.UI.Button creditExitButton;

        private void Awake()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditPanel != null) creditPanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(PlayGame);
            }

            if (settingButton != null)
            {
                settingButton.onClick.AddListener(ShowSettings);
            }

            if (creditButton != null)
            {
                creditButton.onClick.AddListener(ShowCredit);
            }

            if (settingsExitButton != null)
            {
                settingsExitButton.onClick.AddListener(HideSettings);
            }

            if (creditExitButton != null)
            {
                creditExitButton.onClick.AddListener(HideCredit);
            }
        }

        private void OnDisable()
        {
            if (playButton != null)
            {
                playButton.onClick.RemoveListener(PlayGame);
            }

            if (settingButton != null)
            {
                settingButton.onClick.RemoveListener(ShowSettings);
            }

            if (creditButton != null)
            {
                creditButton.onClick.RemoveListener(ShowCredit);
            }

            if (settingsExitButton != null)
            {
                settingsExitButton.onClick.RemoveListener(HideSettings);
            }

            if (creditExitButton != null)
            {
                creditExitButton.onClick.RemoveListener(HideCredit);
            }
        }

        /// <summary>
        /// Loads the target gameplay scene.
        /// </summary>
        public void PlayGame()
        {
            AudioManager.Instance.PlaySFX("click");
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneTransition.LoadScene(gameplaySceneName);
            }
        }

        /// <summary>
        /// Displays the Settings panel.
        /// </summary>
        public void ShowSettings()
        {
            AudioManager.Instance.PlaySFX("click");
            HideCredit();
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
            }
        }

        /// <summary>
        /// Hides the Settings panel.
        /// </summary>
        public void HideSettings()
        {
            AudioManager.Instance.PlaySFX("click");
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Displays the Credit panel.
        /// </summary>
        public void ShowCredit()
        {
            AudioManager.Instance.PlaySFX("click");
            HideSettings();
            if (creditPanel != null)
            {
                creditPanel.SetActive(true);
            }
        }

        /// <summary>
        /// Hides the Credit panel.
        /// </summary>
        public void HideCredit()
        {
            AudioManager.Instance.PlaySFX("click");
            if (creditPanel != null)
            {
                creditPanel.SetActive(false);
            }
        }
    }
}
