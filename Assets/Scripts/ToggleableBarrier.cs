using Gamitech.Audio;
using Gamitech.Juice;
using UnityEngine;

/// <summary>
/// A physical barrier or laser obstacle that deactivates when linked PressurePlates are pressed.
/// Emits burst particles, subtle camera shake, and draws a status connector line to its plate.
/// </summary>
public class ToggleableBarrier : MonoBehaviour
{
    [SerializeField] private PressurePlate[] requiredPlates;
    [SerializeField] private bool hideWhenOpen = true;

    private Collider2D[] _colliders;
    private Renderer[] _renderers;
    private LineRenderer _connectorLine;
    private SpriteSequenceAnimator _sequenceAnimator;
    private bool _isOpen;
    private bool _initialized;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider2D>(true);
        _renderers = GetComponentsInChildren<Renderer>(true);
        _sequenceAnimator = GetComponent<SpriteSequenceAnimator>();
        SetupConnectorLine();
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
        _initialized = true;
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
        bool changed = _isOpen != open;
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

        if (_sequenceAnimator != null)
        {
            _sequenceAnimator.SetActivated(open, !_initialized);
        }
        else if (hideWhenOpen && _renderers != null)
        {
            foreach (Renderer r in _renderers)
            {
                if (r != null && r != _connectorLine)
                {
                    r.enabled = !open;
                }
            }
        }

        if (_connectorLine != null)
        {
            Color c = open ? new Color(0.2f, 0.85f, 0.35f, 0.75f) : new Color(0.85f, 0.25f, 0.25f, 0.30f);
            _connectorLine.startColor = c;
            _connectorLine.endColor = c;
        }

        if (_initialized && changed)
        {
            AudioManager.Instance.PlaySFX("gate");
            if (open)
            {
                JuiceVFX.SpawnBurst(transform.position, new Color(0.95f, 0.55f, 0.2f, 1f), 12, 3.8f, 0.14f, 0.35f, 0.5f);
                CameraShake.Trigger(0.08f, 0.06f);
            }
        }
    }

    private void SetupConnectorLine()
    {
        if (requiredPlates == null || requiredPlates.Length == 0 || requiredPlates[0] == null)
        {
            return;
        }

        _connectorLine = GetComponent<LineRenderer>();
        if (_connectorLine == null)
        {
            _connectorLine = gameObject.AddComponent<LineRenderer>();
        }

        _connectorLine.positionCount = 2;
        _connectorLine.SetPosition(0, requiredPlates[0].transform.position);
        _connectorLine.SetPosition(1, transform.position);
        _connectorLine.startWidth = 0.04f;
        _connectorLine.endWidth = 0.04f;
        _connectorLine.sortingOrder = 0;

        Shader lineShader = Shader.Find("Sprites/Default");
        if (lineShader != null)
        {
            _connectorLine.material = new Material(lineShader);
        }
    }
}
