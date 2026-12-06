using Gamitech.Juice;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gamitech.UI
{
    /// <summary>
    /// Displays a comic-style speech bubble tutorial above the player in SampleScene,
    /// toggling between Tutorial 1 and Tutorial 2 whenever Space is pressed, with pop/float/sparkle juice.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class TutorialBubble : MonoBehaviour
    {
        [Header("Tutorial Sprites (1 -> 2 -> 1)")]
        [SerializeField] private Sprite[] tutorialSprites;

        [Header("Follow & Placement")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 followOffset = new Vector2(0.85f, 1.85f);
        [SerializeField] private float followSmoothSpeed = 12f;

        [Header("Juicing")]
        [SerializeField] private float floatAmplitude = 0.055f;
        [SerializeField] private float floatFrequency = 2.4f;
        [SerializeField] private float swayDegrees = 1.4f;
        [SerializeField] private float entranceDuration = 0.28f;
        [SerializeField] private float switchDuration = 0.22f;

        [Header("Input")]
        [SerializeField] private InputAction toggleAction;

        private SpriteRenderer _sr;
        private Camera _cam;
        private Vector3 _baseScale;
        private Vector3 _followPos;
        private int _currentIndex;
        private int _pendingIndex;
        private bool _isEntering = true;
        private float _entranceTimer;
        private bool _isSwitching;
        private float _switchTimer;
        private bool _swappedInSwitch;
        private float _tiltKick;

        public int CurrentIndex => _currentIndex;
        public Sprite CurrentSprite => _sr != null ? _sr.sprite : null;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _cam = Camera.main;
            _baseScale = transform.localScale;

            if (target == null)
            {
                playerMovement pm = FindAnyObjectByType<playerMovement>();
                if (pm != null)
                {
                    target = pm.transform;
                }
            }

            if (toggleAction == null || toggleAction.bindings.Count == 0)
            {
                toggleAction = new InputAction("TutorialToggle", InputActionType.Button, "<Keyboard>/space");
            }

            if (tutorialSprites != null && tutorialSprites.Length > 0 && tutorialSprites[0] != null)
            {
                _sr.sprite = tutorialSprites[0];
            }

            _currentIndex = 0;
            SnapToTarget();
            transform.localScale = Vector3.zero;
        }

        private void OnEnable()
        {
            if (toggleAction != null)
            {
                toggleAction.performed += OnTogglePerformed;
                toggleAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (toggleAction != null)
            {
                toggleAction.performed -= OnTogglePerformed;
                toggleAction.Disable();
            }
        }

        private void LateUpdate()
        {
            UpdateFollowPosition();
            UpdateAnimation();
        }

        /// <summary>
        /// Cycles to the next tutorial sprite (1 -> 2 -> 1) with comic flip/pop juice.
        /// </summary>
        public void ToggleTutorial()
        {
            if (tutorialSprites == null || tutorialSprites.Length <= 1)
            {
                return;
            }

            _pendingIndex = (_currentIndex + 1) % tutorialSprites.Length;
            _isEntering = false;
            _isSwitching = true;
            _switchTimer = 0f;
            _swappedInSwitch = false;
            _tiltKick = (_pendingIndex % 2 == 0) ? 5.5f : -5.5f;

            JuiceVFX.SpawnBurst(
                transform.position,
                new Color(0.85f, 0.94f, 0.88f, 0.85f),
                6,
                2.2f,
                0.08f,
                0.24f,
                0.15f);
        }

        private void OnTogglePerformed(InputAction.CallbackContext context)
        {
            if (PauseMenuUI.IsGamePaused || GameResultUI.IsResultOpen || SceneTransition.IsFading)
            {
                return;
            }

            ToggleTutorial();
        }

        private void SnapToTarget()
        {
            if (target != null)
            {
                _followPos = ComputeDesiredPosition();
                transform.position = _followPos;
            }
            else
            {
                _followPos = transform.position;
            }
        }

        private void UpdateFollowPosition()
        {
            if (target != null)
            {
                Vector3 desired = ComputeDesiredPosition();
                _followPos = Vector3.Lerp(_followPos, desired, 1f - Mathf.Exp(-followSmoothSpeed * Time.deltaTime));
            }

            float bobY = Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
            transform.position = new Vector3(_followPos.x, _followPos.y + bobY, _followPos.z);
        }

        private Vector3 ComputeDesiredPosition()
        {
            Vector3 p = target.position + new Vector3(followOffset.x, followOffset.y, 0f);

            if (_cam == null)
            {
                _cam = Camera.main;
            }

            if (_cam != null && _cam.orthographic && _sr != null && _sr.sprite != null)
            {
                float halfH = _cam.orthographicSize;
                float halfW = halfH * _cam.aspect;
                Vector3 camPos = _cam.transform.position;
                float halfBubbleW = _sr.sprite.bounds.extents.x * Mathf.Abs(_baseScale.x);
                float halfBubbleH = _sr.sprite.bounds.extents.y * Mathf.Abs(_baseScale.y);

                p.x = Mathf.Clamp(p.x, camPos.x - halfW + halfBubbleW + 0.15f, camPos.x + halfW - halfBubbleW - 0.15f);
                p.y = Mathf.Clamp(p.y, camPos.y - halfH + halfBubbleH + 0.15f, camPos.y + halfH - halfBubbleH - 0.15f);
            }

            return p;
        }

        private void UpdateAnimation()
        {
            float swayAngle = Mathf.Sin(Time.time * (floatFrequency * 0.75f)) * swayDegrees;
            _tiltKick = Mathf.Lerp(_tiltKick, 0f, 1f - Mathf.Exp(-14f * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0f, 0f, swayAngle + _tiltKick);

            if (_isEntering)
            {
                _entranceTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_entranceTimer / Mathf.Max(0.05f, entranceDuration));
                float s = EaseOutBack(t);
                transform.localScale = _baseScale * s;
                if (t >= 1f)
                {
                    _isEntering = false;
                    transform.localScale = _baseScale;
                }
                return;
            }

            if (_isSwitching)
            {
                _switchTimer += Time.deltaTime;
                float dur = Mathf.Max(0.08f, switchDuration);
                float half = dur * 0.35f;

                if (_switchTimer < half)
                {
                    float u = _switchTimer / half;
                    float sx = Mathf.Lerp(1f, 0.32f, u);
                    float sy = Mathf.Lerp(1f, 1.15f, u);
                    transform.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, _baseScale.z);
                }
                else
                {
                    if (!_swappedInSwitch)
                    {
                        _swappedInSwitch = true;
                        _currentIndex = _pendingIndex;
                        if (tutorialSprites != null && _currentIndex >= 0 && _currentIndex < tutorialSprites.Length && tutorialSprites[_currentIndex] != null)
                        {
                            _sr.sprite = tutorialSprites[_currentIndex];
                        }
                    }

                    float u = Mathf.Clamp01((_switchTimer - half) / (dur - half));
                    float eased = EaseOutBack(u);
                    float sx = Mathf.LerpUnclamped(0.32f, 1f, eased);
                    float sy = Mathf.LerpUnclamped(1.15f, 1f, eased);
                    transform.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, _baseScale.z);

                    if (u >= 1f)
                    {
                        _isSwitching = false;
                        transform.localScale = _baseScale;
                    }
                }
                return;
            }

            transform.localScale = _baseScale;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}

