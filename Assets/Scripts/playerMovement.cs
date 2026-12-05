using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles 2D movement (A/D on ground and in air), variable-height jumping
/// (short tap vs long hold Space), sprite flipping, and Animator state updates.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class playerMovement : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 10.5f;
    [SerializeField, Range(0.1f, 1f)] private float jumpCutMultiplier = 0.45f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.85f, 0.14f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Input Actions")]
    [SerializeField] private InputAction moveAction;
    [SerializeField] private InputAction jumpAction;

    private Rigidbody2D _rb;
    private BoxCollider2D _boxCollider;
    private SpriteRenderer _spriteRenderer;
    private Animator _animator;

    private float _moveInput;
    private bool _jumpRequested;
    private bool _jumpCutRequested;
    private bool _controlsEnabled = true;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _boxCollider = GetComponent<BoxCollider2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _animator = GetComponent<Animator>();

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
            jumpAction.started += OnJumpStarted;
            jumpAction.canceled += OnJumpCanceled;
            jumpAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (jumpAction != null)
        {
            jumpAction.started -= OnJumpStarted;
            jumpAction.canceled -= OnJumpCanceled;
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
            UpdateAnimator(IsGrounded());
            return;
        }

        _moveInput = moveAction != null ? moveAction.ReadValue<float>() : 0f;
        UpdateFacingDirection();
        UpdateAnimator(IsGrounded());
    }

    private void FixedUpdate()
    {
        if (!_controlsEnabled)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _jumpRequested = false;
            _jumpCutRequested = false;
            return;
        }

        Vector2 velocity = _rb.linearVelocity;
        bool grounded = IsGrounded();

        // Allow horizontal movement both on ground and while airborne.
        velocity.x = _moveInput * moveSpeed;

        // Long jump starts with full jumpForce; short jump cuts velocity on early release.
        if (_jumpRequested)
        {
            if (grounded)
            {
                velocity.y = jumpForce;
            }

            _jumpRequested = false;
        }

        if (_jumpCutRequested)
        {
            if (velocity.y > 0f)
            {
                velocity.y *= jumpCutMultiplier;
            }

            _jumpCutRequested = false;
        }

        _rb.linearVelocity = velocity;
        UpdateAnimator(grounded);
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
            _jumpCutRequested = false;
        }
    }

    /// <summary>
    /// Resets velocity and pending jump requests (used on respawn).
    /// </summary>
    public void ResetMovementState()
    {
        _jumpRequested = false;
        _jumpCutRequested = false;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }

    private void UpdateFacingDirection()
    {
        if (_spriteRenderer == null)
        {
            return;
        }

        if (_moveInput > 0.01f)
        {
            _spriteRenderer.flipX = false;
        }
        else if (_moveInput < -0.01f)
        {
            _spriteRenderer.flipX = true;
        }
    }

    private void UpdateAnimator(bool grounded)
    {
        if (_animator == null)
        {
            return;
        }

        float horizontalSpeed = Mathf.Abs(_moveInput) > 0.01f
            ? Mathf.Abs(_moveInput * moveSpeed)
            : (_rb != null ? Mathf.Abs(_rb.linearVelocity.x) : 0f);

        _animator.SetFloat(SpeedHash, horizontalSpeed);
        _animator.SetBool(IsGroundedHash, grounded);
        if (_rb != null)
        {
            _animator.SetFloat(VerticalVelocityHash, _rb.linearVelocity.y);
        }
    }

    private void OnJumpStarted(InputAction.CallbackContext context)
    {
        if (_controlsEnabled)
        {
            _jumpRequested = true;
        }
    }

    private void OnJumpCanceled(InputAction.CallbackContext context)
    {
        if (_controlsEnabled)
        {
            _jumpCutRequested = true;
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
