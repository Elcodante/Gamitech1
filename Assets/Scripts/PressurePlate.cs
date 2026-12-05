using System;
using System.Collections.Generic;
using Gamitech.Audio;
using Gamitech.Juice;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Trigger plate activated when a Player or Corpse stays on top of it.
/// Includes press-down animation, Point Light2D feedback, and optional connector lines.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PressurePlate : MonoBehaviour
{
    [SerializeField] private Color inactiveColor = new Color(0.85f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color activeColor = new Color(0.2f, 0.85f, 0.35f, 1f);
    [SerializeField] private float pressDepth = 0.06f;
    [SerializeField] private float pressSpeed = 14f;
    [SerializeField] private ToggleableBarrier[] controlledBarriers;

    private readonly HashSet<Collider2D> _occupants = new HashSet<Collider2D>();
    private SpriteRenderer _spriteRenderer;
    private Renderer _renderer;
    private Light2D _light2D;
    private LineRenderer _connectorLine;
    private SpriteSequenceAnimator _sequenceAnimator;
    private MaterialPropertyBlock _propBlock;
    private Vector3 _baseLocalPosition;
    private bool _hasBasePos;
    private bool _isPressed;
    private bool _initialized;

    public bool IsPressed => _isPressed;
    public event Action<bool> StateChanged;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _renderer = GetComponent<Renderer>();
        _light2D = GetComponentInChildren<Light2D>(true);
        _sequenceAnimator = GetComponent<SpriteSequenceAnimator>();
        _propBlock = new MaterialPropertyBlock();
        _baseLocalPosition = transform.localPosition;
        _hasBasePos = true;

        SetupConnectorLine();
        UpdateVisuals(true);
        _initialized = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsValidActivator(other))
        {
            return;
        }

        _occupants.Add(other);
        RefreshState();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (_occupants.Remove(other))
        {
            RefreshState();
        }
    }

    private void Update()
    {
        if (_hasBasePos && _sequenceAnimator == null)
        {
            Vector3 targetPos = _baseLocalPosition + (_isPressed ? new Vector3(0f, -pressDepth, 0f) : Vector3.zero);
            if (transform.localPosition != targetPos)
            {
                transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * pressSpeed);
            }
        }

        if (_occupants.Count == 0)
        {
            return;
        }

        _occupants.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        RefreshState();
    }

    private bool IsValidActivator(Collider2D other)
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        int corpseLayer = LayerMask.NameToLayer("Corpse");
        int layer = other.gameObject.layer;
        return layer == playerLayer || layer == corpseLayer || other.CompareTag("Player");
    }

    private void RefreshState()
    {
        bool pressedNow = _occupants.Count > 0;
        if (pressedNow == _isPressed)
        {
            return;
        }

        _isPressed = pressedNow;
        UpdateVisuals(!_initialized);

        if (_isPressed)
        {
            AudioManager.Instance.PlaySFX("plate");
        }

        if (controlledBarriers != null)
        {
            foreach (ToggleableBarrier barrier in controlledBarriers)
            {
                if (barrier != null)
                {
                    barrier.SetOpen(_isPressed);
                }
            }
        }

        StateChanged?.Invoke(_isPressed);
    }

    private void SetupConnectorLine()
    {
        if (controlledBarriers == null || controlledBarriers.Length == 0 || controlledBarriers[0] == null)
        {
            return;
        }

        _connectorLine = GetComponent<LineRenderer>();
        if (_connectorLine == null)
        {
            _connectorLine = gameObject.AddComponent<LineRenderer>();
        }

        _connectorLine.positionCount = 2;
        _connectorLine.SetPosition(0, transform.position);
        _connectorLine.SetPosition(1, controlledBarriers[0].transform.position);
        _connectorLine.startWidth = 0.04f;
        _connectorLine.endWidth = 0.04f;
        _connectorLine.sortingOrder = 0;

        Shader lineShader = Shader.Find("Sprites/Default");
        if (lineShader != null)
        {
            _connectorLine.material = new Material(lineShader);
        }
    }

    private void UpdateVisuals(bool immediate = false)
    {
        if (_sequenceAnimator != null)
        {
            _sequenceAnimator.SetActivated(_isPressed, immediate);
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.white;
            }
        }

        Color targetColor = _isPressed ? activeColor : inactiveColor;
        if (_sequenceAnimator == null)
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = targetColor;
            }
            else if (_renderer != null)
            {
                _renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_Color", targetColor);
                _propBlock.SetColor("_BaseColor", targetColor);
                _renderer.SetPropertyBlock(_propBlock);
            }
        }

        if (_light2D != null)
        {
            _light2D.color = targetColor;
            _light2D.intensity = _isPressed ? 1.5f : 0.7f;
        }

        if (_connectorLine != null)
        {
            Color lineColor = targetColor;
            lineColor.a = _isPressed ? 0.75f : 0.30f;
            _connectorLine.startColor = lineColor;
            _connectorLine.endColor = lineColor;
        }
    }
}
