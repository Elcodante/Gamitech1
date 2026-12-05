using Gamitech.Juice;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Displays remaining player lives, level title, and restart prompt in the top-left corner,
/// with a scale-punch pulse whenever lives change.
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
    private VisualElement _hudBar;
    private float _punchTimer;
    private int _lastLives = -1;
    private bool _isCriticalLife;

    private const float PunchDuration = 0.22f;

    public VisualElement Root => _uiDocument != null ? _uiDocument.rootVisualElement : null;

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

        CacheElements();

        if (playerDeath != null)
        {
            playerDeath.LivesChanged += UpdateLives;
            playerDeath.OutOfLives += OnOutOfLives;
            UpdateLives(playerDeath.RemainingLives, playerDeath.MaxLives);
        }
    }

    private void Start()
    {
        JuiceVFX.EnsureAmbientDust();

        if (playerDeath == null)
        {
            playerDeath = FindAnyObjectByType<PlayerDeath>();
        }

        if (playerDeath != null)
        {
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

    private void Update()
    {
        if (_punchTimer > 0f && _livesLabel != null)
        {
            _punchTimer = Mathf.Max(0f, _punchTimer - Time.unscaledDeltaTime);
            float t = 1f - (_punchTimer / PunchDuration);
            float scale = Mathf.Lerp(1.35f, 1.0f, t);
            _livesLabel.style.scale = new StyleScale(new Scale(new Vector2(scale, scale)));
        }

        if (_isCriticalLife && _hudBar != null)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 5f) + 1f) * 0.5f;
            Color borderCol = Color.Lerp(new Color(0.35f, 0.12f, 0.15f, 1f), new Color(0.94f, 0.27f, 0.27f, 1f), pulse);
            _hudBar.style.borderTopColor = borderCol;
            _hudBar.style.borderBottomColor = borderCol;
            _hudBar.style.borderLeftColor = borderCol;
            _hudBar.style.borderRightColor = borderCol;
        }
    }

    private void CacheElements()
    {
        VisualElement root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
        if (root == null)
        {
            return;
        }

        _hudBar = root.Q<VisualElement>("hud-bar");
        _levelLabel = root.Q<Label>("level-label");
        _livesLabel = root.Q<Label>("lives-label");
        _statusLabel = root.Q<Label>("status-label");

        if (_levelLabel != null)
        {
            _levelLabel.text = levelTitle;
        }

        if (_statusLabel != null)
        {
            _statusLabel.text = "A/D: Gerak | Space: Loncat | E: Mati | R: Restart";
        }
    }

    private void UpdateLives(int remaining, int max)
    {
        if (_livesLabel != null)
        {
            _livesLabel.text = $"Nyawa: {remaining} / {max}";
            if (_lastLives >= 0 && remaining < _lastLives)
            {
                _punchTimer = PunchDuration;
                _livesLabel.style.scale = new StyleScale(new Scale(new Vector2(1.35f, 1.35f)));
            }
        }

        _isCriticalLife = remaining == 1;
        _lastLives = remaining;
    }

    private void OnOutOfLives()
    {
        if (_statusLabel != null)
        {
            _statusLabel.text = "Nyawa Habis! Tekan R untuk Restart";
        }
    }
}
