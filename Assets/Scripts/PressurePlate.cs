using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trigger plate activated when a Player or Corpse stays on top of it.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PressurePlate : MonoBehaviour
{
    [SerializeField] private Color inactiveColor = new Color(0.85f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color activeColor = new Color(0.2f, 0.85f, 0.35f, 1f);
    [SerializeField] private ToggleableBarrier[] controlledBarriers;

    private readonly HashSet<Collider2D> _occupants = new HashSet<Collider2D>();
    private SpriteRenderer _spriteRenderer;
    private Renderer _renderer;
    private MaterialPropertyBlock _propBlock;
    private bool _isPressed;

    public bool IsPressed => _isPressed;
    public event Action<bool> StateChanged;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _renderer = GetComponent<Renderer>();
        _propBlock = new MaterialPropertyBlock();
        UpdateVisuals();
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
        UpdateVisuals();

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

    private void UpdateVisuals()
    {
        Color targetColor = _isPressed ? activeColor : inactiveColor;
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = targetColor;
            return;
        }

        if (_renderer == null)
        {
            return;
        }

        _renderer.GetPropertyBlock(_propBlock);
        _propBlock.SetColor("_Color", targetColor);
        _propBlock.SetColor("_BaseColor", targetColor);
        _renderer.SetPropertyBlock(_propBlock);
    }
}
