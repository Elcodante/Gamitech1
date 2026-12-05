using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level exit trigger. Can require one or more PressurePlates to be pressed before unlocking.
/// Triggers LevelCompleted when reached while unlocked.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ExitDoor : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "MainMenu";
    [SerializeField] private PressurePlate[] requiredPlates;
    [SerializeField] private Color lockedColor = new Color(0.45f, 0.45f, 0.5f, 1f);
    [SerializeField] private Color unlockedColor = new Color(0.2f, 0.85f, 0.95f, 1f);

    private SpriteRenderer _spriteRenderer;
    private Renderer _renderer;
    private MaterialPropertyBlock _propBlock;
    private bool _isUnlocked;
    private bool _completed;

    public bool IsUnlocked => _isUnlocked;
    public string NextSceneName => nextSceneName;

    public event Action<string> LevelCompleted;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _renderer = GetComponent<Renderer>();
        _propBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (requiredPlates != null)
        {
            foreach (PressurePlate plate in requiredPlates)
            {
                if (plate != null)
                {
                    plate.StateChanged += OnPlateStateChanged;
                }
            }
        }

        RefreshUnlockState();
    }

    private void OnDisable()
    {
        if (requiredPlates != null)
        {
            foreach (PressurePlate plate in requiredPlates)
            {
                if (plate != null)
                {
                    plate.StateChanged -= OnPlateStateChanged;
                }
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_isUnlocked || _completed)
        {
            return;
        }

        int playerLayer = LayerMask.NameToLayer("Player");
        if (other.gameObject.layer != playerLayer && !other.CompareTag("Player"))
        {
            return;
        }

        _completed = true;

        if (LevelCompleted != null)
        {
            LevelCompleted.Invoke(nextSceneName);
            return;
        }

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private void OnPlateStateChanged(bool _)
    {
        RefreshUnlockState();
    }

    private void RefreshUnlockState()
    {
        bool unlocked = true;
        if (requiredPlates != null && requiredPlates.Length > 0)
        {
            foreach (PressurePlate plate in requiredPlates)
            {
                if (plate == null || !plate.IsPressed)
                {
                    unlocked = false;
                    break;
                }
            }
        }

        _isUnlocked = unlocked;

        Color targetColor = _isUnlocked ? unlockedColor : lockedColor;
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = targetColor;
            return;
        }

        if (_renderer != null)
        {
            _renderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_Color", targetColor);
            _propBlock.SetColor("_BaseColor", targetColor);
            _renderer.SetPropertyBlock(_propBlock);
        }
    }
}
