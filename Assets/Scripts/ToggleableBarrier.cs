using UnityEngine;

/// <summary>
/// A physical barrier or laser obstacle that deactivates when linked PressurePlates are pressed.
/// </summary>
public class ToggleableBarrier : MonoBehaviour
{
    [SerializeField] private PressurePlate[] requiredPlates;
    [SerializeField] private bool hideWhenOpen = true;

    private Collider2D[] _colliders;
    private Renderer[] _renderers;
    private bool _isOpen;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider2D>(true);
        _renderers = GetComponentsInChildren<Renderer>(true);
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

        EvaluatePlates();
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

    /// <summary>
    /// Directly sets whether the barrier is open (disabled).
    /// </summary>
    public void SetOpen(bool open)
    {
        if (requiredPlates != null && requiredPlates.Length > 0)
        {
            EvaluatePlates();
            return;
        }

        ApplyState(open);
    }

    private void OnPlateStateChanged(bool _)
    {
        EvaluatePlates();
    }

    private void EvaluatePlates()
    {
        if (requiredPlates == null || requiredPlates.Length == 0)
        {
            return;
        }

        bool allPressed = true;
        foreach (PressurePlate plate in requiredPlates)
        {
            if (plate == null || !plate.IsPressed)
            {
                allPressed = false;
                break;
            }
        }

        ApplyState(allPressed);
    }

    private void ApplyState(bool open)
    {
        _isOpen = open;

        if (_colliders != null)
        {
            foreach (Collider2D col in _colliders)
            {
                if (col != null)
                {
                    col.enabled = !open;
                }
            }
        }

        if (hideWhenOpen && _renderers != null)
        {
            foreach (Renderer r in _renderers)
            {
                if (r != null)
                {
                    r.enabled = !open;
                }
            }
        }
    }
}

