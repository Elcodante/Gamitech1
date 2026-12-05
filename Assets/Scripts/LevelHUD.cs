using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Displays current level name, concept hint, remaining lives, and restart prompt using UI Toolkit.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class LevelHUD : MonoBehaviour
{
    [SerializeField] private string levelTitle = "Level 1 - Mati = Jembatan";
    [SerializeField] private PlayerDeath playerDeath;

    private UIDocument _uiDocument;
    private Label _levelLabel;
    private Label _livesLabel;
    private Label _statusLabel;

    private void Awake()
    {
        _uiDocument = GetComponent<UIDocument>();
    }

    private void OnEnable()
    {
        if (playerDeath == null)
        {
            playerDeath = FindAnyObjectByType<PlayerDeath>();
        }

        VisualElement root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
        if (root != null)
        {
            _levelLabel = root.Q<Label>("level-label");
            _livesLabel = root.Q<Label>("lives-label");
            _statusLabel = root.Q<Label>("status-label");

            if (_levelLabel != null)
            {
                _levelLabel.text = levelTitle;
            }

            if (_statusLabel != null)
            {
                _statusLabel.text = "A/D: Gerak | Space: Loncat | R: Restart";
            }
        }

        if (playerDeath != null)
        {
            playerDeath.LivesChanged += UpdateLives;
            playerDeath.OutOfLives += OnOutOfLives;
            UpdateLives(playerDeath.RemainingLives, playerDeath.MaxLives);
        }
    }

    private void OnDisable()
    {
        if (playerDeath != null)
        {
            playerDeath.LivesChanged -= UpdateLives;
            playerDeath.OutOfLives -= OnOutOfLives;
        }
    }

    private void UpdateLives(int remaining, int max)
    {
        if (_livesLabel != null)
        {
            _livesLabel.text = $"Nyawa: {remaining} / {max}";
        }
    }

    private void OnOutOfLives()
    {
        if (_statusLabel != null)
        {
            _statusLabel.text = "Nyawa Habis! Tekan R untuk Restart";
        }
    }
}

