using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles 2D horizontal movement (A/D) while grounded and jumping (Space)
/// using the Unity Input System. Horizontal steering is disabled while airborne.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class playerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpForce = 10f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.85f, 0.14f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Input Actions")]
    [SerializeField] private InputAction moveAction;
    [SerializeField] private InputAction jumpAction;

    private Rigidbody2D _rb;
    private BoxCollider2D _boxCollider;

    private float _moveInput;
    private bool _jumpRequested;
    private bool _controlsEnabled = true;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _boxCollider = GetComponent<BoxCollider2D>();

        _rb.freezeRotation = true;

        if (groundLayer.value == 0)
        {
            groundLayer = LayerMask.GetMask("Ground", "Corpse", "Default");
        }

        InitializeDefaultInputActions();
    }

    private void OnEnable()
    {
        if (moveAction != null)
        {
            moveAction.Enable();
        }

        if (jumpAction != null)
        {
            jumpAction.performed += OnJumpPerformed;
            jumpAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (jumpAction != null)
        {
            jumpAction.performed -= OnJumpPerformed;
            jumpAction.Disable();
        }

        if (moveAction != null)
        {
            moveAction.Disable();
        }
    }

    private void Update()
    {
        if (!_controlsEnabled)
        {
            _moveInput = 0f;
            return;
        }

        _moveInput = moveAction != null ? moveAction.ReadValue<float>() : 0f;
    }

    private void FixedUpdate()
    {
        if (!_controlsEnabled)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _jumpRequested = false;
            return;
        }

        Vector2 velocity = _rb.linearVelocity;
        bool grounded = IsGrounded();

        // Disable horizontal steering while airborne; keep takeoff momentum.
        if (grounded)
        {
            velocity.x = _moveInput * moveSpeed;

            if (_jumpRequested)
            {
                velocity.y = jumpForce;
            }
        }

        _jumpRequested = false;
        _rb.linearVelocity = velocity;
    }

    /// <summary>
    /// Returns true when the player is resting on Ground or Corpse layers.
    /// </summary>
    public bool IsGrounded()
    {
        if (_boxCollider == null)
        {
            return false;
        }

        Vector2 checkCenter;
        if (groundCheck != null)
        {
            checkCenter = groundCheck.position;
        }
        else
        {
            Bounds b = _boxCollider.bounds;
            checkCenter = new Vector2(b.center.x, b.min.y - (groundCheckSize.y * 0.5f));
        }

        Collider2D hit = Physics2D.OverlapBox(checkCenter, groundCheckSize, 0f, groundLayer);
        return hit != null && hit != _boxCollider;
    }

    /// <summary>
    /// Enables or disables player movement controls.
    /// </summary>
    public void SetControlsEnabled(bool isEnabled)
    {
        _controlsEnabled = isEnabled;
        if (!isEnabled)
        {
            _moveInput = 0f;
            _jumpRequested = false;
        }
    }

    /// <summary>
    /// Resets velocity and pending jump requests (used on respawn).
    /// </summary>
    public void ResetMovementState()
    {
        _jumpRequested = false;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        if (_controlsEnabled)
        {
            _jumpRequested = true;
        }
    }

    private void InitializeDefaultInputActions()
    {
        if (moveAction == null || moveAction.bindings.Count == 0)
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
        }

        if (jumpAction == null || jumpAction.bindings.Count == 0)
        {
            jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 center;
        if (groundCheck != null)
        {
            center = groundCheck.position;
        }
        else if (TryGetComponent<BoxCollider2D>(out var col))
        {
            Bounds b = col.bounds;
            center = new Vector2(b.center.x, b.min.y - (groundCheckSize.y * 0.5f));
        }
        else
        {
            center = transform.position;
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(center, groundCheckSize);
    }
}
