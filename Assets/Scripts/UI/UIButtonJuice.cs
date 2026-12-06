using Gamitech.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gamitech.UI
{
    /// <summary>
    /// Adds responsive hover micro-lift, press nudge, optional idle hover pulse,
    /// and staggered OutBack entrance animation to uGUI buttons using unscaled time.
    /// </summary>
    public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Interaction Scale")]
        [SerializeField] private float hoverScale = 1.05f;
        [SerializeField] private float pressScale = 0.95f;
        [SerializeField] private float scaleSpeed = 16f;

        [Header("Hover Tilt / Pulse")]
        [SerializeField] private float hoverTiltDegrees = 0f;
        [SerializeField] private bool hoverPulse = false;

        [Header("Staggered Entrance")]
        [SerializeField] private bool includeInStagger = true;

        private Vector3 _baseScale = Vector3.one;
        private Quaternion _baseRotation = Quaternion.identity;
        private bool _cachedBase;
        private bool _isHovered;
        private bool _isPressed;
        private bool _isEntering;
        private float _entranceDelay;
        private float _entranceElapsed;
        private float _entranceDuration = 0.22f;

        public bool IncludeInStagger => includeInStagger;

        private void Awake()
        {
            CacheBaseTransform();
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPressed = false;
            _isEntering = false;
            if (_cachedBase)
            {
                transform.localScale = _baseScale;
                transform.localRotation = _baseRotation;
            }
        }

        private void Update()
        {
            CacheBaseTransform();

            if (_isEntering)
            {
                if (_entranceDelay > 0f)
                {
                    _entranceDelay -= Time.unscaledDeltaTime;
                    transform.localScale = _baseScale * 0.72f;
                    return;
                }

                _entranceElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_entranceElapsed / _entranceDuration);
                float eased = EaseOutBack(t);
                float s = Mathf.LerpUnclamped(0.72f, 1f, eased);
                transform.localScale = _baseScale * s;

                if (t >= 1f)
                {
                    _isEntering = false;
                    transform.localScale = _baseScale;
                }
                return;
            }

            float targetMul = 1f;
            if (_isPressed)
            {
                targetMul = pressScale;
            }
            else if (_isHovered)
            {
                targetMul = hoverScale;
                if (hoverPulse)
                {
                    targetMul += Mathf.Sin(Time.unscaledTime * 8f) * 0.025f;
                }
            }

            Vector3 targetScale = _baseScale * targetMul;
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, 1f - Mathf.Exp(-scaleSpeed * Time.unscaledDeltaTime));

            if (Mathf.Abs(hoverTiltDegrees) > 0.01f)
            {
                float targetAngle = _isHovered && !_isPressed ? hoverTiltDegrees : 0f;
                Quaternion targetRot = _baseRotation * Quaternion.Euler(0f, 0f, targetAngle);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, 1f - Mathf.Exp(-scaleSpeed * Time.unscaledDeltaTime));
            }
        }

        /// <summary>
        /// Triggers a staggered OutBack scale entrance after the specified delay.
        /// </summary>
        public void PlayEntrance(float delay, float duration = 0.22f)
        {
            CacheBaseTransform();
            _isHovered = false;
            _isPressed = false;
            _isEntering = true;
            _entranceDelay = Mathf.Max(0f, delay);
            _entranceElapsed = 0f;
            _entranceDuration = Mathf.Max(0.05f, duration);
            transform.localScale = _baseScale * 0.72f;
        }

        /// <summary>
        /// Configures hover/stagger parameters cleanly from setup or editor scripts.
        /// </summary>
        public void Configure(float customHoverScale, float customPressScale, float customHoverTilt, bool pulseOnHover, bool allowStagger)
        {
            hoverScale = customHoverScale;
            pressScale = customPressScale;
            hoverTiltDegrees = customHoverTilt;
            hoverPulse = pulseOnHover;
            includeInStagger = allowStagger;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isHovered && !_isEntering)
            {
                AudioManager.Instance.PlayUIHover();
            }
            _isHovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        private void CacheBaseTransform()
        {
            if (_cachedBase)
            {
                return;
            }

            _baseScale = transform.localScale;
            _baseRotation = transform.localRotation;
            _cachedBase = true;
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

