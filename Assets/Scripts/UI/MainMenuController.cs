using Gamitech.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gamitech.UI
{
    /// <summary>
    /// Controls the uGUI Main Menu Canvas interactions, scene transition to SampleScene,
    /// Quit button (hidden on WebGL), and the Settings and Credit modal panels.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Transition")]
        [SerializeField] private string gameplaySceneName = "SampleScene";

        [Header("Main Menu Buttons")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button settingButton;
        [SerializeField] private UnityEngine.UI.Button creditButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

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

#if UNITY_WEBGL && !UNITY_EDITOR
            if (quitButton != null)
            {
                quitButton.gameObject.SetActive(false);
            }
#endif
        }

        private void OnEnable()
        {
            if (playButton != null) playButton.onClick.AddListener(PlayGame);
            if (settingButton != null) settingButton.onClick.AddListener(ShowSettings);
            if (creditButton != null) creditButton.onClick.AddListener(ShowCredit);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
            if (settingsExitButton != null) settingsExitButton.onClick.AddListener(HideSettings);
            if (creditExitButton != null) creditExitButton.onClick.AddListener(HideCredit);
        }

        private void OnDisable()
        {
            if (playButton != null) playButton.onClick.RemoveListener(PlayGame);
            if (settingButton != null) settingButton.onClick.RemoveListener(ShowSettings);
            if (creditButton != null) creditButton.onClick.RemoveListener(ShowCredit);
            if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
            if (settingsExitButton != null) settingsExitButton.onClick.RemoveListener(HideSettings);
            if (creditExitButton != null) creditExitButton.onClick.RemoveListener(HideCredit);
        }

        /// <summary>
        /// Loads the target gameplay scene.
        /// </summary>
        public void PlayGame()
        {
            if (SceneTransition.IsFading) return;
            AudioManager.Instance.PlaySFX("click");
            ClearSelection();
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
            ClearSelection();
            if (creditPanel != null) creditPanel.SetActive(false);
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
            ClearSelection();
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
            ClearSelection();
            if (settingsPanel != null) settingsPanel.SetActive(false);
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
            ClearSelection();
            if (creditPanel != null)
            {
                creditPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Quits the application (Desktop / Editor only; hidden in WebGL builds).
        /// </summary>
        public void QuitGame()
        {
            AudioManager.Instance.PlaySFX("click");
            ClearSelection();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif !UNITY_WEBGL
            Application.Quit();
#endif
        }

        private static void ClearSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}
