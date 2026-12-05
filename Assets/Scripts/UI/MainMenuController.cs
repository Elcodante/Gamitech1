using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Gamitech.UI
{
    /// <summary>
    /// Controls the Main Menu UI interactions, scene transition to SampleScene,
    /// and the Settings and Credit modal panels.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string gameplaySceneName = "SampleScene";

        private UIDocument _uiDocument;
        private Button _playButton;
        private Button _settingButton;
        private Button _creditButton;
        private Button _settingsExitButton;
        private Button _creditExitButton;
        private VisualElement _settingsOverlay;
        private VisualElement _creditOverlay;

        /// <summary>
        /// Exposes the root VisualElement for runtime inspection and testing.
        /// </summary>
        public VisualElement Root => _uiDocument != null ? _uiDocument.rootVisualElement : null;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            if (root == null)
            {
                return;
            }

            _playButton = root.Q<Button>("play-button");
            _settingButton = root.Q<Button>("setting-button");
            _creditButton = root.Q<Button>("credit-button");
            _settingsExitButton = root.Q<Button>("settings-exit-button");
            _creditExitButton = root.Q<Button>("credit-exit-button");
            _settingsOverlay = root.Q<VisualElement>("settings-overlay");
            _creditOverlay = root.Q<VisualElement>("credit-overlay");

            if (_playButton != null)
            {
                _playButton.clicked += PlayGame;
            }

            if (_settingButton != null)
            {
                _settingButton.clicked += ShowSettings;
            }

            if (_creditButton != null)
            {
                _creditButton.clicked += ShowCredit;
            }

            if (_settingsExitButton != null)
            {
                _settingsExitButton.clicked += HideSettings;
            }

            if (_creditExitButton != null)
            {
                _creditExitButton.clicked += HideCredit;
            }

            HideSettings();
            HideCredit();
        }

        private void OnDisable()
        {
            if (_playButton != null)
            {
                _playButton.clicked -= PlayGame;
            }

            if (_settingButton != null)
            {
                _settingButton.clicked -= ShowSettings;
            }

            if (_creditButton != null)
            {
                _creditButton.clicked -= ShowCredit;
            }

            if (_settingsExitButton != null)
            {
                _settingsExitButton.clicked -= HideSettings;
            }

            if (_creditExitButton != null)
            {
                _creditExitButton.clicked -= HideCredit;
            }
        }

        /// <summary>
        /// Loads the target gameplay scene.
        /// </summary>
        public void PlayGame()
        {
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
        }

        /// <summary>
        /// Displays the Settings panel overlay.
        /// </summary>
        public void ShowSettings()
        {
            HideCredit();
            if (_settingsOverlay != null)
            {
                _settingsOverlay.style.display = DisplayStyle.Flex;
            }
        }

        /// <summary>
        /// Hides the Settings panel overlay.
        /// </summary>
        public void HideSettings()
        {
            if (_settingsOverlay != null)
            {
                _settingsOverlay.style.display = DisplayStyle.None;
            }
        }

        /// <summary>
        /// Displays the Credit panel overlay.
        /// </summary>
        public void ShowCredit()
        {
            HideSettings();
            if (_creditOverlay != null)
            {
                _creditOverlay.style.display = DisplayStyle.Flex;
            }
        }

        /// <summary>
        /// Hides the Credit panel overlay.
        /// </summary>
        public void HideCredit()
        {
            if (_creditOverlay != null)
            {
                _creditOverlay.style.display = DisplayStyle.None;
            }
        }
    }
}
