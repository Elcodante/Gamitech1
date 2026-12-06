using Gamitech.Audio;
using Gamitech.Juice;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles 2D movement (A/D on ground and in air), variable-height jumping
/// (short tap vs long hold Space), Coyote Time, Jump Buffering,
/// Squash & Stretch, footstep/landing dust, sprite flipping, and Animator states.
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

    [Header("Game Feel (Coyote & Buffer)")]
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("Squash & Stretch")]
    [SerializeField] private Vector2 jumpSquashScale = new Vector2(0.85f, 1.16f);
    [SerializeField] private Vector2 landSquashScale = new Vector2(1.18f, 0.85f);
    [SerializeField] private float squashRecoverSpeed = 14f;

    [Header("Dust & Afterimage VFX")]
    [SerializeField] private float runDustInterval = 0.18f;
    [SerializeField] private float footstepInterval = 0.28f;
    [SerializeField] private float afterimageInterval = 0.06f;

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

    private Vector3 _baseScale;
    private float _moveInput;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private float _runDustTimer;
    private float _footstepTimer;
    private float _afterimageTimer;
    private bool _jumpCutRequested;
    private bool _wasGrounded;
    private bool _controlsEnabled = true;

    public bool IsCoyoteActive => _coyoteTimer > 0f;
    public bool HasJumpBuffer => _jumpBufferTimer > 0f;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _boxCollider = GetComponent<BoxCollider2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _animator = GetComponent<Animator>();

        _baseScale = transform.localScale;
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
        RecoverSquashStretch();

        bool grounded = IsGrounded();

        if (!_controlsEnabled)
        {
            _moveInput = 0f;
            UpdateAnimator(grounded);
            return;
        }

        _moveInput = moveAction != null ? moveAction.ReadValue<float>() : 0f;

        if (_jumpBufferTimer > 0f)
        {
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - Time.deltaTime);
        }

        UpdateRunDust(grounded);
        UpdateJumpAfterimage(grounded);
        UpdateFacingDirection();
        UpdateAnimator(grounded);
    }

    private void FixedUpdate()
    {
        if (!_controlsEnabled)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _jumpBufferTimer = 0f;
            _jumpCutRequested = false;
            return;
        }

        Vector2 velocity = _rb.linearVelocity;
        bool grounded = IsGrounded();

        // Landing feedback (squash + dust + land SFX) when transitioning from air to ground.
        if (!_wasGrounded && grounded && velocity.y <= 0.1f)
        {
            ApplySquashStretch(landSquashScale);
            JuiceVFX.SpawnDust(GetFeetPosition(), 5, 1.5f, 0.12f);
            AudioManager.Instance.PlaySFX("land");
        }

        if (grounded)
        {
            _coyoteTimer = coyoteTime;
        }
        else
        {
            _coyoteTimer = Mathf.Max(0f, _coyoteTimer - Time.fixedDeltaTime);
        }

        // Allow horizontal movement both on ground and while airborne.
        velocity.x = _moveInput * moveSpeed;

        // Execute buffered jump if grounded or within Coyote Time window.
        if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
        {
            velocity.y = jumpForce;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            ApplySquashStretch(jumpSquashScale);
            JuiceVFX.SpawnDust(GetFeetPosition(), 6, 1.8f, 0.13f);
            AudioManager.Instance.PlaySFX("jump");
        }

        if (_jumpCutRequested)
        {
            if (velocity.y > 0f)
            {
                velocity.y *= jumpCutMultiplier;
            }

            _jumpCutRequested = false;
        }

        _wasGrounded = grounded;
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
            _jumpBufferTimer = 0f;
            _jumpCutRequested = false;
        }
    }

    /// <summary>
    /// Resets velocity, timers, scale, and pending jump requests (used on respawn).
    /// </summary>
    public void ResetMovementState()
    {
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
        _jumpCutRequested = false;
        _wasGrounded = false;
        transform.localScale = _baseScale;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }

    private void ApplySquashStretch(Vector2 factor)
    {
        transform.localScale = new Vector3(_baseScale.x * factor.x, _baseScale.y * factor.y, _baseScale.z);
    }

    private void RecoverSquashStretch()
    {
        if (transform.localScale != _baseScale)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Time.deltaTime * squashRecoverSpeed);
        }
    }

    private void UpdateRunDust(bool grounded)
    {
        if (grounded && Mathf.Abs(_moveInput) > 0.1f)
        {
            _runDustTimer -= Time.deltaTime;
            if (_runDustTimer <= 0f)
            {
                _runDustTimer = runDustInterval;
                JuiceVFX.SpawnDust(GetFeetPosition(), 2, 0.9f, 0.09f);
            }

            _footstepTimer -= Time.deltaTime;
            if (_footstepTimer <= 0f)
            {
                _footstepTimer = footstepInterval;
                AudioManager.Instance.PlaySFX("footstep");
            }
        }
        else
        {
            _runDustTimer = 0f;
            _footstepTimer = 0f;
        }
    }

    private void UpdateJumpAfterimage(bool grounded)
    {
        if (!grounded && _spriteRenderer != null && _rb != null && Mathf.Abs(_rb.linearVelocity.y) > 2.5f)
        {
            _afterimageTimer -= Time.deltaTime;
            if (_afterimageTimer <= 0f)
            {
                _afterimageTimer = afterimageInterval;
                JuiceVFX.SpawnAfterimage(
                    _spriteRenderer.sprite,
                    transform.position,
                    transform.localScale,
                    _spriteRenderer.flipX,
                    new Color(0.55f, 0.85f, 1.0f, 0.42f),
                    0.18f);
            }
        }
        else
        {
            _afterimageTimer = 0f;
        }
    }

    private Vector3 GetFeetPosition()
    {
        if (groundCheck != null)
        {
            return groundCheck.position;
        }

        return _boxCollider != null
            ? new Vector3(_boxCollider.bounds.center.x, _boxCollider.bounds.min.y, 0f)
            : transform.position;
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
            _jumpBufferTimer = jumpBufferTime;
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
